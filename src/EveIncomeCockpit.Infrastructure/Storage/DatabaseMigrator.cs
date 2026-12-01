using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Brings a database to the latest schema: refuses newer schemas before touching the file,
/// backs up existing data first, and applies every migration atomically with its version.
/// </summary>
public sealed class DatabaseMigrator(IReadOnlyList<Migration> migrations, DatabaseBackup backup)
{
    public int LatestVersion => migrations.Count == 0 ? 0 : migrations[^1].Version;

    public MigrationResult Migrate(string databasePath)
    {
        var path = DatabasePath.Validate(databasePath);
        var currentVersion = ExistingVersion(path);

        if (currentVersion > LatestVersion)
        {
            throw new NewerSchemaException(currentVersion, LatestVersion);
        }

        var pending = migrations.Where(migration => migration.Version > currentVersion).ToList();

        if (pending.Count == 0)
        {
            return new MigrationResult(currentVersion, currentVersion, BackupPath: null);
        }

        var backupPath = currentVersion > 0 ? backup.Create(path, $"before-v{pending[0].Version}") : null;
        ApplyAll(path, pending);

        return new MigrationResult(currentVersion, LatestVersion, backupPath);
    }

    private static int ExistingVersion(string path)
    {
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            return 0;
        }

        // Read-only first: a newer schema must not be changed, not even by switching to WAL.
        using var connection = SqliteConnections.OpenReadOnly(path);

        return SchemaVersion.Read(connection);
    }

    private static void ApplyAll(string path, IReadOnlyList<Migration> pending)
    {
        using var connection = SqliteConnections.OpenReadWrite(path);

        foreach (var migration in pending)
        {
            Apply(connection, migration);
        }
    }

    private static void Apply(SqliteConnection connection, Migration migration)
    {
        using var transaction = connection.BeginTransaction();

        foreach (var statement in migration.Statements)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = statement;
            command.ExecuteNonQuery();
        }

        SchemaVersion.Write(connection, transaction, migration.Version);
        transaction.Commit();
    }
}
