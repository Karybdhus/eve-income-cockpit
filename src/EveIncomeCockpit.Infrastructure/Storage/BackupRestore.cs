using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Lists the database backups and puts one back. The app holds the database open while it runs, so a restore is
/// only scheduled; the next start replaces the database before anything opens it. The database being replaced is
/// backed up first, so a restore can itself be undone.
/// </summary>
public sealed class BackupRestore(string databasePath, DatabaseBackup backup)
{
    private const string MarkerName = "restore-pending.txt";

    public IReadOnlyList<BackupFile> List()
    {
        var folder = DatabaseBackup.FolderOf(databasePath);

        if (!Directory.Exists(folder))
        {
            return [];
        }

        return Directory.GetFiles(folder, Path.GetFileNameWithoutExtension(databasePath) + "-*.sqlite")
            .Select(path => BackupFile.Parse(path))
            .OfType<BackupFile>()
            .OrderByDescending(file => file.CreatedAt)
            .ToList();
    }

    /// <summary>The backup the next start will restore, if any.</summary>
    public BackupFile? Pending()
    {
        var marker = MarkerPath();

        if (!File.Exists(marker))
        {
            return null;
        }

        var name = File.ReadAllText(marker).Trim();

        return List().FirstOrDefault(file => file.Name == name);
    }

    public void Schedule(BackupFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (!List().Any(known => known.Name == file.Name))
        {
            throw new FileNotFoundException("Only a backup of this database can be restored.", file.Name);
        }

        File.WriteAllText(MarkerPath(), file.Name);
    }

    public void Cancel()
    {
        File.Delete(MarkerPath());
    }

    /// <summary>
    /// Called at startup before the database is opened. Returns the restored backup, or null when none was
    /// scheduled. A scheduled backup that vanished or is damaged is dropped and the database stays as it was.
    /// </summary>
    public BackupFile? ApplyPending()
    {
        var file = Pending();
        var marker = MarkerPath();

        if (file is null)
        {
            File.Delete(marker);
            return null;
        }

        // Copied out first: backing up the current database may remove the oldest backup, which could be this one.
        var staged = databasePath + ".restoring";
        File.Delete(staged);
        if (!TryStage(file.Path, staged))
        {
            File.Delete(staged);
            File.Delete(marker);
            throw new InvalidDataException($"Backup is damaged and was not restored: {file.Name}");
        }

        backup.Create(databasePath, "before-restore");
        ReplaceDatabase(staged);
        File.Delete(marker);

        return file;
    }

    private static bool TryStage(string backupPath, string stagedPath)
    {
        try
        {
            CopyConsistent(backupPath, stagedPath);

            return DatabaseBackup.PassesIntegrityCheck(stagedPath);
        }
        catch (SqliteException)
        {
            return false;
        }
    }

    private string MarkerPath()
    {
        return Path.Combine(Path.GetDirectoryName(databasePath)!, MarkerName);
    }

    // Through SQLite's backup API, so content still in a backup's write-ahead log comes along.
    private static void CopyConsistent(string sourcePath, string targetPath)
    {
        using var source = SqliteConnections.OpenReadOnly(sourcePath);
        using var target = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = targetPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        }.ToString());

        target.Open();
        source.BackupDatabase(target);
    }

    // The side files belong to the old database; left behind, SQLite would replay them into the restored one.
    private void ReplaceDatabase(string staged)
    {
        File.Delete(databasePath + "-wal");
        File.Delete(databasePath + "-shm");
        File.Move(staged, databasePath, overwrite: true);
    }
}
