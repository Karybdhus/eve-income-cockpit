using EveIncomeCockpit.App;
using EveIncomeCockpit.App.ViewModels;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class RealDataCopyTests : IDisposable
{
    private readonly TemporaryDatabase _real = new();
    private readonly TemporaryDatabase _test = new();
    private readonly RealDataCopy _copy;

    public RealDataCopyTests()
    {
        Fill(_real, "real");
        _copy = new RealDataCopy(_real.FilePath, _test.FilePath, new DatabaseBackup(new FixedTimeProvider()));
    }

    [Fact]
    public void The_first_start_copies_the_real_data_without_its_logins()
    {
        Assert.True(_copy.ApplyPending());

        Assert.Equal("real", _test.Scalar("SELECT text FROM notes;"));
        Assert.Equal("Pilot", _test.Scalar("SELECT name FROM characters;"));
        Assert.Equal(0L, _test.Scalar("""
            SELECT COUNT(*) FROM characters
            WHERE is_connected = 1 OR access_token_cipher IS NOT NULL OR refresh_token_cipher IS NOT NULL;
            """));
        Assert.DoesNotContain("refresh-secret", File.ReadAllText(_test.FilePath), StringComparison.Ordinal);
    }

    [Fact]
    public void The_real_data_keeps_its_logins()
    {
        _copy.ApplyPending();

        Assert.Equal(1L, _real.Scalar("SELECT COUNT(*) FROM characters WHERE is_connected = 1 AND refresh_token_cipher IS NOT NULL;"));
    }

    [Fact]
    public void Later_starts_keep_the_test_data_until_a_copy_is_scheduled()
    {
        Fill(_test, "tested");

        Assert.False(_copy.ApplyPending());
        Assert.Equal("tested", _test.Scalar("SELECT text FROM notes;"));

        _copy.Schedule();

        Assert.True(_copy.ApplyPending());
        Assert.Equal("real", _test.Scalar("SELECT text FROM notes;"));
        Assert.False(_copy.IsPending);
        Assert.Single(Directory.GetFiles(_test.BackupFolder, "*-before-copy.sqlite"));
    }

    [Fact]
    public void The_copy_works_while_the_installed_app_has_its_database_open()
    {
        using var open = SqliteConnections.OpenReadWrite(_real.FilePath);
        using var command = open.CreateCommand();
        command.CommandText = "UPDATE notes SET text = 'just synced';";
        command.ExecuteNonQuery();

        _copy.ApplyPending();

        Assert.Equal("just synced", _test.Scalar("SELECT text FROM notes;"));
    }

    [Fact]
    public void A_failed_copy_leaves_the_test_data_as_it_was()
    {
        Fill(_test, "tested");
        File.WriteAllText(_real.FilePath, "not a database");
        _copy.Schedule();

        Assert.ThrowsAny<Exception>(() => _copy.ApplyPending());

        Assert.Equal("tested", _test.Scalar("SELECT text FROM notes;"));
        Assert.False(_copy.IsPending);
        Assert.False(File.Exists(_test.FilePath + ".copying"));
    }

    [Fact]
    public void Without_an_installed_app_the_test_app_starts_empty()
    {
        File.Delete(_real.FilePath);

        Assert.False(_copy.ApplyPending());
        Assert.False(File.Exists(_test.FilePath));
    }

    [Fact]
    public void The_downloaded_game_data_comes_along()
    {
        File.WriteAllText(Path.Combine(_real.Folder, "recipes.tsv"), "recipe");

        _copy.ApplyPending();

        Assert.Equal("recipe", File.ReadAllText(Path.Combine(_test.Folder, "recipes.tsv")));
    }

    [Fact]
    public void The_settings_schedule_and_cancel_a_copy()
    {
        var settings = new RealDataSettingsViewModel(_copy, () => { }, "");
        Assert.True(settings.CanCopy);

        settings.CopyCommand.Execute(null);
        Assert.True(_copy.IsPending);
        Assert.Equal(UiText.RealDataPending, settings.Status);
        Assert.False(settings.CanCopy);

        settings.CancelCopyCommand.Execute(null);
        Assert.False(_copy.IsPending);
        Assert.True(settings.CanCopy);
    }

    public void Dispose()
    {
        _real.Dispose();
        _test.Dispose();
    }

    private static void Fill(TemporaryDatabase database, string note)
    {
        database.Execute($"""
            CREATE TABLE notes (text TEXT);
            INSERT INTO notes VALUES ('{note}');
            CREATE TABLE characters (name TEXT, is_connected INTEGER, access_token_cipher BLOB, refresh_token_cipher BLOB,
                access_token_expires_at TEXT);
            INSERT INTO characters VALUES ('Pilot', 1, 'access-secret', 'refresh-secret', '2026-12-01T12:00:00Z');
            """);
    }
}
