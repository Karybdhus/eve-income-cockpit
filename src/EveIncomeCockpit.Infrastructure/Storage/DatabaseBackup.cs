using System.Globalization;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Creates a consistent copy of the database (including committed WAL content) through SQLite's
/// online backup API and verifies it before anyone relies on it. Existing files are never overwritten.
/// </summary>
public sealed class DatabaseBackup(TimeProvider timeProvider)
{
    private const string BackupFolder = "backups";

    public string Create(string databasePath, string reason)
    {
        var backupPath = BackupPathFor(databasePath, reason);
        CopyDatabase(databasePath, backupPath);
        Verify(databasePath, backupPath);

        return backupPath;
    }

    private string BackupPathFor(string databasePath, string reason)
    {
        var folder = Path.Combine(Path.GetDirectoryName(databasePath)!, BackupFolder);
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
