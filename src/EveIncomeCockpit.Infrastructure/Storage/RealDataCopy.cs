namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Gives the test app a fresh copy of the installed app's data. The source is only read, also while the installed app
/// runs. Logins are left out: two apps sharing a refresh token could sign each other out at CCP. The app holds its
/// database open, so the copy is scheduled and made by the next start.
/// </summary>
public sealed class RealDataCopy(string sourceDatabasePath, string databasePath, DatabaseBackup backup)
{
    private const string MarkerName = "real-data-pending.txt";
    private const string BackupReason = "before-copy";

    public bool SourceExists => File.Exists(sourceDatabasePath);

    public bool IsPending => File.Exists(MarkerPath());

    public void Schedule()
    {
        File.WriteAllText(MarkerPath(), "");
    }

    public void Cancel()
    {
        File.Delete(MarkerPath());
    }

    /// <summary>
    /// Called at startup before the database is opened: copies when it was scheduled or when there is no database yet.
    /// The replaced database is backed up first. True when the data was copied.
    /// </summary>
    public bool ApplyPending()
    {
        var isFirstStart = !File.Exists(databasePath);

        if (!IsPending && !isFirstStart)
        {
            return false;
        }

        // Dropped first, so a copy that fails is reported once and does not block every later start.
        if (IsPending)
        {
            Cancel();
        }

        if (!SourceExists)
        {
            return false;
        }

        return CopyNow();
    }

    /// <summary>Copies right away; nothing may hold the database open.</summary>
    public bool CopyNow()
    {
        Directory.CreateDirectory(Folder());

        var staged = databasePath + ".copying";
        File.Delete(staged);

        try
        {
            Stage(staged);

            if (File.Exists(databasePath))
            {
                backup.Create(databasePath, BackupReason);
            }

            DatabaseFiles.Replace(databasePath, staged);
        }
        finally
        {
            File.Delete(staged);
        }

        CopyStaticData();

        return true;
    }

    private void Stage(string staged)
    {
        DatabaseFiles.CopyConsistent(sourceDatabasePath, staged);
        RemoveLogins(staged);

        if (!DatabaseBackup.PassesIntegrityCheck(staged))
        {
            throw new InvalidDataException("The copy of the installed app's data is damaged and was not used.");
        }
    }

    // A rollback journal keeps the staged copy in one file; secure_delete overwrites the removed tokens.
    private static void RemoveLogins(string staged)
    {
        using var connection = SqliteConnections.OpenReadWrite(staged);
        using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode = DELETE;
            PRAGMA secure_delete = ON;
            UPDATE characters SET is_connected = 0, access_token_cipher = NULL, refresh_token_cipher = NULL,
                access_token_expires_at = NULL;
            """;
        command.ExecuteNonQuery();
    }

    // Downloaded game data (recipes, names) decides numbers too, so the test app calculates with the same tables.
    private void CopyStaticData()
    {
        var source = Path.GetDirectoryName(sourceDatabasePath)!;

        foreach (var file in Directory.GetFiles(source, "*.tsv").Append(Path.Combine(source, "static-data-versions.json")).Where(File.Exists))
        {
            File.Copy(file, Path.Combine(Folder(), Path.GetFileName(file)), overwrite: true);
        }
    }

    private string Folder()
    {
        return Path.GetDirectoryName(databasePath)!;
    }

    private string MarkerPath()
    {
        return Path.Combine(Folder(), MarkerName);
    }
}
