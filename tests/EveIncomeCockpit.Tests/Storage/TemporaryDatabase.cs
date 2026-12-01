using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

/// <summary>
/// An isolated database folder per test, removed afterwards.
/// </summary>
internal sealed class TemporaryDatabase : IDisposable
{
    public TemporaryDatabase()
    {
        Folder = Path.Combine(Path.GetTempPath(), "eic-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Folder);
        FilePath = Path.Combine(Folder, "cockpit.sqlite");
    }

    public string Folder { get; }

    public string FilePath { get; }

    public string BackupFolder => Path.Combine(Folder, "backups");

    public void Execute(string sql)
    {
        using var connection = SqliteConnections.OpenReadWrite(FilePath);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public object? Scalar(string sql)
    {
        using var connection = SqliteConnections.OpenReadOnly(FilePath);
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        return command.ExecuteScalar();
    }

    public void Dispose()
    {
        Directory.Delete(Folder, recursive: true);
    }
}
