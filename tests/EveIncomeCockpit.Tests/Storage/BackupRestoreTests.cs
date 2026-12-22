using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class BackupRestoreTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly DatabaseBackup _backup = new(new FixedTimeProvider());
    private readonly BackupRestore _restore;

    public BackupRestoreTests()
    {
        _database.Execute("CREATE TABLE notes (text TEXT); INSERT INTO notes VALUES ('first');");
        _restore = new BackupRestore(_database.FilePath, _backup);
    }

    [Fact]
    public void Backups_are_listed_newest_first_with_time_and_reason()
    {
        _backup.Create(_database.FilePath, "manual");

        var file = Assert.Single(_restore.List());

        Assert.Equal("manual", file.Reason);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero), file.CreatedAt);
    }

    [Fact]
    public void A_scheduled_restore_replaces_the_database_at_the_next_start_and_keeps_the_replaced_one()
    {
        _backup.Create(_database.FilePath, "manual");
        _database.Execute("INSERT INTO notes VALUES ('second');");
        _restore.Schedule(_restore.List()[0]);

        var restored = _restore.ApplyPending();

        Assert.Equal("manual", restored?.Reason);
        Assert.Equal(1L, CountNotes(_database.FilePath));
        Assert.Null(_restore.Pending());
        var before = Assert.Single(_restore.List(), file => file.Reason == "before-restore");
        Assert.Equal(2L, CountNotes(before.Path));
    }

    [Fact]
    public void The_oldest_kept_backup_can_be_restored_although_the_safety_backup_pushes_it_out()
    {
        _backup.Create(_database.FilePath, "a-oldest");
        _database.Execute("INSERT INTO notes VALUES ('second');");
        _backup.Create(_database.FilePath, "b");
        _backup.Create(_database.FilePath, "c");
        _restore.Schedule(_restore.List().Single(file => file.Reason == "a-oldest"));

        _restore.ApplyPending();

        Assert.Equal(1L, CountNotes(_database.FilePath));
    }

    [Fact]
    public void Without_a_scheduled_restore_nothing_changes()
    {
        Assert.Null(_restore.ApplyPending());
        Assert.Equal(1L, CountNotes(_database.FilePath));
    }

    [Fact]
    public void The_very_first_start_without_a_data_folder_has_nothing_to_restore()
    {
        var restore = new BackupRestore(Path.Combine(_database.Folder, "not-created-yet", "cockpit.sqlite"), _backup);

        Assert.Null(restore.ApplyPending());
    }

    [Fact]
    public void A_cancelled_restore_is_not_applied()
    {
        _backup.Create(_database.FilePath, "manual");
        _database.Execute("INSERT INTO notes VALUES ('second');");
        _restore.Schedule(_restore.List()[0]);

        _restore.Cancel();

        Assert.Null(_restore.ApplyPending());
        Assert.Equal(2L, CountNotes(_database.FilePath));
    }

    [Fact]
    public void A_damaged_backup_is_refused_and_the_database_stays_as_it_was()
    {
        var path = _backup.Create(_database.FilePath, "manual");
        _database.Execute("INSERT INTO notes VALUES ('second');");
        _restore.Schedule(_restore.List()[0]);
        File.WriteAllText(path, "not a database");

        Assert.Throws<InvalidDataException>(() => _restore.ApplyPending());

        Assert.Equal(2L, CountNotes(_database.FilePath));
        Assert.Null(_restore.Pending());
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static long CountNotes(string path)
    {
        using var connection = SqliteConnections.OpenReadOnly(path);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM notes;";

        return (long)command.ExecuteScalar()!;
    }
}
