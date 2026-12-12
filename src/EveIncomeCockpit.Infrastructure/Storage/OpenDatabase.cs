using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Holds one connection open while the app runs. Connections are not pooled, and SQLite checkpoints the write-ahead
/// log whenever its last connection closes, so without this every single write would be copied into the database
/// file at once. With it, SQLite checkpoints in larger batches and a page written many times is copied once.
/// The same connection tells caches when other connections committed (<see cref="DataVersion"/>).
/// </summary>
public sealed class OpenDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DataVersion? _version;

    public OpenDatabase(string databasePath, DataVersion? version = null)
    {
        _connection = SqliteConnections.OpenReadWrite(databasePath);
        _version = version;
        _version?.Watch(_connection);
    }

    public void Dispose()
    {
        _version?.Stop();
        _connection.Dispose();
    }
}
