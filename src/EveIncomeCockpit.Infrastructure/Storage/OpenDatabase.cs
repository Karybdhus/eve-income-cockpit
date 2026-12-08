using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Holds one connection open while the app runs. Connections are not pooled, and SQLite checkpoints the write-ahead
/// log whenever its last connection closes, so without this every single write would be copied into the database
/// file at once. With it, SQLite checkpoints in larger batches and a page written many times is copied once.
/// </summary>
public sealed class OpenDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public OpenDatabase(string databasePath)
    {
        _connection = SqliteConnections.OpenReadWrite(databasePath);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}
