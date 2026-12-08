using System.Security.Cryptography;

using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class DatabaseMigratorTests
{
    [Fact]
    public void A_new_database_is_created_at_the_latest_version_without_a_backup()
    {
        using var database = new TemporaryDatabase();
        var migrator = new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(new FixedTimeProvider()));

        var result = migrator.Migrate(database.FilePath);

        Assert.Equal(0, result.FromVersion);
        Assert.Equal(migrator.LatestVersion, result.ToVersion);
        Assert.Null(result.BackupPath);
        Assert.Equal((long)migrator.LatestVersion, database.Scalar("PRAGMA user_version;"));
    }

    // Answers cached before the bodies moved apart keep their body; read item types and groups are dropped.
    [Fact]
    public void Cached_esi_answers_keep_their_body_when_it_moves_to_its_own_table()
    {
        using var database = new TemporaryDatabase();
        new DatabaseMigrator(MigrationCatalog.All.Take(23).ToList(), new DatabaseBackup(new FixedTimeProvider())).Migrate(database.FilePath);
        database.Execute("""
            INSERT INTO esi_cache VALUES ('1:/characters/1/wallet', '1000.5', '"v1"', '2026-12-01T00:00:00Z', NULL, 1, '2026-12-01T00:00:00Z');
            INSERT INTO esi_cache VALUES ('public:/universe/types/34?language=en', '{}', NULL, '2026-12-01T00:00:00Z', NULL, 1, '2026-12-01T00:00:00Z');
            """);

        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(new FixedTimeProvider())).Migrate(database.FilePath);

        Assert.Equal("1000.5", database.Scalar("SELECT body FROM esi_cache_bodies WHERE cache_key = '1:/characters/1/wallet';"));
        Assert.Equal("\"v1\"", database.Scalar("SELECT etag FROM esi_cache WHERE cache_key = '1:/characters/1/wallet';"));
        Assert.Equal(1L, database.Scalar("SELECT COUNT(*) FROM esi_cache;"));
    }

    [Fact]
    public void Existing_data_is_backed_up_and_kept_when_a_migration_is_added()
    {
        using var database = new TemporaryDatabase();
        TestMigrations.Migrator(TestMigrations.Notes).Migrate(database.FilePath);
        database.Execute("INSERT INTO notes VALUES ('kept');");

        var result = TestMigrations.Migrator(TestMigrations.Notes, TestMigrations.Tags).Migrate(database.FilePath);

        Assert.Equal(2, result.ToVersion);
        Assert.NotNull(result.BackupPath);
        Assert.True(File.Exists(result.BackupPath));
        Assert.Equal("kept", database.Scalar("SELECT text FROM notes;"));
    }

    [Fact]
    public void Repeated_migration_changes_nothing()
    {
        using var database = new TemporaryDatabase();
        var migrator = TestMigrations.Migrator(TestMigrations.Notes);
        migrator.Migrate(database.FilePath);

        var result = migrator.Migrate(database.FilePath);

        Assert.Equal(1, result.FromVersion);
        Assert.Equal(1, result.ToVersion);
        Assert.Null(result.BackupPath);
    }

    [Fact]
    public void A_failing_migration_rolls_back_completely_and_keeps_the_previous_version()
    {
        using var database = new TemporaryDatabase();
        TestMigrations.Migrator(TestMigrations.Notes).Migrate(database.FilePath);

        Assert.ThrowsAny<Exception>(
            () => TestMigrations.Migrator(TestMigrations.Notes, TestMigrations.Broken).Migrate(database.FilePath));

        Assert.Equal(1L, database.Scalar("PRAGMA user_version;"));
        Assert.Equal(0L, database.Scalar("SELECT count(*) FROM sqlite_master WHERE name = 'half_done';"));
    }

    [Fact]
    public void A_newer_schema_is_rejected_without_changing_a_single_byte()
    {
        using var database = new TemporaryDatabase();
        TestMigrations.Migrator(TestMigrations.Notes, TestMigrations.Tags).Migrate(database.FilePath);
        var before = FileHash(database.FilePath);

        var error = Assert.Throws<NewerSchemaException>(
            () => TestMigrations.Migrator(TestMigrations.Notes).Migrate(database.FilePath));

        Assert.Equal(2, error.DatabaseVersion);
        Assert.Equal(before, FileHash(database.FilePath));
        Assert.False(Directory.Exists(database.BackupFolder));
    }

    [Theory]
    [InlineData("")]
    [InlineData("relative/cockpit.sqlite")]
    [InlineData(@"\server\share\cockpit.sqlite")]
    public void Invalid_database_paths_are_refused_before_opening(string path)
    {
        Assert.Throws<ArgumentException>(() => TestMigrations.Migrator(TestMigrations.Notes).Migrate(path));
    }

    private static string FileHash(string path)
    {
        return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    }
}
