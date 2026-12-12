namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Deletes everything the app stored about the user: the database with its settings and tokens, its backups, a
/// scheduled restore and the Linux token key. The app holds the database open, so the deletion is scheduled and
/// done by the next start before anything opens it. Static game data and the error log hold nothing personal and stay.
/// </summary>
public sealed class DataWipe(string databasePath)
{
    private const string MarkerName = "wipe-pending.txt";

    private static readonly string[] PersonalFiles = ["restore-pending.txt", "token.key"];

    public bool IsPending => File.Exists(MarkerPath());

    public void Schedule()
    {
        File.WriteAllText(MarkerPath(), "");
    }

    public void Cancel()
    {
        File.Delete(MarkerPath());
    }

    /// <summary>Called at startup before the database is opened. True when the data was deleted.</summary>
    public bool ApplyPending()
    {
        if (!IsPending)
        {
            return false;
        }

        File.Delete(databasePath);
        File.Delete(databasePath + "-wal");
        File.Delete(databasePath + "-shm");
        DeleteBackups();

        foreach (var name in PersonalFiles)
        {
            File.Delete(Path.Combine(Folder(), name));
        }

        File.Delete(MarkerPath());

        return true;
    }

    private void DeleteBackups()
    {
        var backups = DatabaseBackup.FolderOf(databasePath);

        if (Directory.Exists(backups))
        {
            Directory.Delete(backups, recursive: true);
        }
    }

    private string Folder()
    {
        return Path.GetDirectoryName(Path.GetFullPath(databasePath))!;
    }

    private string MarkerPath()
    {
        return Path.Combine(Folder(), MarkerName);
    }
}
