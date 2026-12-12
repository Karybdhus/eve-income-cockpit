using System.Globalization;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Creates a consistent copy of the database (including committed WAL content) through SQLite's
/// online backup API and verifies it before anyone relies on it. Existing files are never overwritten. Only the newest
/// backups are kept: each is a full copy of the database, taken before every schema change.
/// </summary>
public sealed class DatabaseBackup(TimeProvider timeProvider)
{
    public const int Kept = 3;

    private const string BackupFolder = "backups";

    public string Create(string databasePath, string reason)
    {
        var backupPath = BackupPathFor(databasePath, reason);
        CopyDatabase(databasePath, backupPath);
        Verify(databasePath, backupPath);
        RemoveOlderThanKept(databasePath, Path.GetDirectoryName(backupPath)!);

        return backupPath;
    }

    public static string FolderOf(string databasePath)
    {
        return Path.Combine(Path.GetDirectoryName(databasePath)!, BackupFolder);
    }

    public static bool PassesIntegrityCheck(string path)
    {
        using var connection = SqliteConnections.OpenReadOnly(path);

        return PassesIntegrityCheck(connection);
    }

    private string BackupPathFor(string databasePath, string reason)
    {
        var folder = FolderOf(databasePath);
        Directory.CreateDirectory(folder);

        var timestamp = timeProvider.GetUtcNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var name = $"{Path.GetFileNameWithoutExtension(databasePath)}-{timestamp}-{reason}.sqlite";
        var backupPath = Path.Combine(folder, name);

        if (File.Exists(backupPath))
        {
            throw new IOException($"Backup already exists and is not overwritten: {backupPath}");
        }

        return backupPath;
    }

    private static void CopyDatabase(string databasePath, string backupPath)
    {
        using var source = SqliteConnections.OpenReadOnly(databasePath);
        using var target = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = backupPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        }.ToString());

        target.Open();
        source.BackupDatabase(target);
    }

    // The timestamp in the name sorts the backups by age; SQLite's side files go with their backup.
    private static void RemoveOlderThanKept(string databasePath, string folder)
    {
        var older = Directory.GetFiles(folder, Path.GetFileNameWithoutExtension(databasePath) + "-*.sqlite")
            .Order(StringComparer.Ordinal)
            .SkipLast(Kept);

        foreach (var backup in older)
        {
            File.Delete(backup);
            File.Delete(backup + "-shm");
            File.Delete(backup + "-wal");
        }
    }

    private static void Verify(string databasePath, string backupPath)
    {
        using var source = SqliteConnections.OpenReadOnly(databasePath);
        using var backup = SqliteConnections.OpenReadOnly(backupPath);

        if (!PassesIntegrityCheck(backup) || SchemaVersion.Read(backup) != SchemaVersion.Read(source))
        {
            throw new InvalidOperationException($"Backup verification failed: {backupPath}");
        }
    }

    private static bool PassesIntegrityCheck(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA integrity_check;";

        return string.Equals(command.ExecuteScalar() as string, "ok", StringComparison.Ordinal);
    }
}
