using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Moves the user's data once out of the old location inside the installer's application folder. Only the
/// app's own files move (database with its journal files, token key, backups); the installer's files stay.
/// Nothing is moved if the target already holds a database, so two databases are never merged or overwritten.
/// </summary>
public static class LegacyDataMove
{
    private const string BackupFolder = "backups";
    private const string TokenKeyFile = "token.key";

    private static readonly string[] DatabaseSuffixes = ["", "-wal", "-shm"];

    /// <summary>
    /// Returns true if data was moved. Throws <see cref="IOException"/> if the old database is still in use,
    /// for example by a second running instance; nothing has been moved then.
    /// </summary>
    public static bool MoveIfNeeded(string legacyFolder, string targetDatabasePath)
    {
        ArgumentNullException.ThrowIfNull(legacyFolder);
        ArgumentNullException.ThrowIfNull(targetDatabasePath);

        var legacyDatabase = Path.Combine(legacyFolder, DatabasePath.DatabaseFileName);

        if (!File.Exists(legacyDatabase) || File.Exists(targetDatabasePath))
        {
            return false;
        }

        WriteJournalIntoDatabase(legacyDatabase);

        var targetFolder = Path.GetDirectoryName(targetDatabasePath)!;
        Directory.CreateDirectory(targetFolder);

        MoveDatabase(legacyDatabase, targetDatabasePath);
        MoveFileIfPresent(Path.Combine(legacyFolder, TokenKeyFile), Path.Combine(targetFolder, TokenKeyFile));
        MoveBackups(Path.Combine(legacyFolder, BackupFolder), Path.Combine(targetFolder, BackupFolder));

        return true;
    }

    // After an unclean exit committed changes may still sit in the WAL. Writing them into the database file
    // first means the file alone is complete, so it can never arrive at the new place without its changes.
    private static void WriteJournalIntoDatabase(string database)
    {
        using (var connection = SqliteConnections.OpenReadWrite(database))
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";

            using var reader = command.ExecuteReader();

            if (reader.Read() && reader.GetInt32(0) != 0)
            {
                throw new IOException("The old database is still in use and cannot be moved.");
            }
        }

        SqliteConnection.ClearAllPools();
    }

    private static void MoveDatabase(string source, string target)
    {
        foreach (var suffix in DatabaseSuffixes)
        {
            MoveFileIfPresent(source + suffix, target + suffix);
        }
    }

    private static void MoveBackups(string sourceFolder, string targetFolder)
    {
        if (!Directory.Exists(sourceFolder))
        {
            return;
        }

        Directory.CreateDirectory(targetFolder);

        foreach (var file in Directory.EnumerateFiles(sourceFolder))
        {
            MoveFileIfPresent(file, Path.Combine(targetFolder, Path.GetFileName(file)));
        }

        if (!Directory.EnumerateFileSystemEntries(sourceFolder).Any())
        {
            Directory.Delete(sourceFolder);
        }
    }

    // An existing target file is never overwritten; the source then stays where it is.
    private static void MoveFileIfPresent(string source, string target)
    {
        if (File.Exists(source) && !File.Exists(target))
        {
            File.Move(source, target);
        }
    }
}
