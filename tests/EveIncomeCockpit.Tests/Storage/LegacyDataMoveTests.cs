using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class LegacyDataMoveTests : IDisposable
{
    private readonly TemporaryDatabase _legacy = new();
    private readonly string _targetFolder = Path.Combine(Path.GetTempPath(), "eic-tests", Guid.NewGuid().ToString("N"));

    private string TargetDatabase => Path.Combine(_targetFolder, "cockpit.sqlite");

    [Fact]
    public void Old_data_moves_with_backups_and_token_key_and_the_installer_files_stay()
    {
        _legacy.Execute("CREATE TABLE marker (value TEXT); INSERT INTO marker VALUES ('kept');");
        SqliteConnection.ClearAllPools();
        Directory.CreateDirectory(_legacy.BackupFolder);
        File.WriteAllText(Path.Combine(_legacy.BackupFolder, "cockpit-before-v3.sqlite"), "backup");
        File.WriteAllText(Path.Combine(_legacy.Folder, "token.key"), "key");
        Directory.CreateDirectory(Path.Combine(_legacy.Folder, "current"));

        var moved = LegacyDataMove.MoveIfNeeded(_legacy.Folder, TargetDatabase);

        Assert.True(moved);
        Assert.Equal("kept", ReadMarker(TargetDatabase));
        Assert.True(File.Exists(Path.Combine(_targetFolder, "token.key")));
        Assert.True(File.Exists(Path.Combine(_targetFolder, "backups", "cockpit-before-v3.sqlite")));
        Assert.False(File.Exists(_legacy.FilePath));
        Assert.True(Directory.Exists(Path.Combine(_legacy.Folder, "current")));
    }

    [Fact]
    public void An_existing_database_at_the_target_is_never_overwritten()
    {
        _legacy.Execute("CREATE TABLE marker (value TEXT);");
        SqliteConnection.ClearAllPools();
        Directory.CreateDirectory(_targetFolder);
        File.WriteAllText(TargetDatabase, "newer");

        var moved = LegacyDataMove.MoveIfNeeded(_legacy.Folder, TargetDatabase);

        Assert.False(moved);
        Assert.Equal("newer", File.ReadAllText(TargetDatabase));
        Assert.True(File.Exists(_legacy.FilePath));
    }

    [Fact]
    public void Without_old_data_nothing_happens()
    {
        Assert.False(LegacyDataMove.MoveIfNeeded(_legacy.Folder, TargetDatabase));
        Assert.False(Directory.Exists(_targetFolder));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        _legacy.Dispose();

        if (Directory.Exists(_targetFolder))
        {
            Directory.Delete(_targetFolder, recursive: true);
        }
    }

    private static string ReadMarker(string databasePath)
    {
        using var connection = SqliteConnections.OpenReadOnly(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM marker;";

        return (string)command.ExecuteScalar()!;
    }
}
