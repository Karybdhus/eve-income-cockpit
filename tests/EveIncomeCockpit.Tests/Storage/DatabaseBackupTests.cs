using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class DatabaseBackupTests
{
    [Fact]
    public void Backup_contains_committed_wal_data_and_passes_verification()
    {
        using var database = new TemporaryDatabase();
        TestMigrations.Migrator(TestMigrations.Notes).Migrate(database.FilePath);
        database.Execute("INSERT INTO notes VALUES ('in wal');");

        var backupPath = new DatabaseBackup(new FixedTimeProvider()).Create(database.FilePath, "manual");

        using var backup = SqliteConnections.OpenReadOnly(backupPath);
        using var command = backup.CreateCommand();
        command.CommandText = "SELECT text FROM notes;";
        Assert.Equal("in wal", command.ExecuteScalar());
        Assert.Equal(1, SchemaVersion.Read(backup));
    }

    [Fact]
    public void An_existing_backup_is_never_overwritten()
    {
        using var database = new TemporaryDatabase();
        TestMigrations.Migrator(TestMigrations.Notes).Migrate(database.FilePath);
        var backup = new DatabaseBackup(new FixedTimeProvider());
        backup.Create(database.FilePath, "manual");

        Assert.Throws<IOException>(() => backup.Create(database.FilePath, "manual"));
    }
}
