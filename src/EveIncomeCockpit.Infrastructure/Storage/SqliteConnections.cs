using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Opens SQLite connections with the project defaults. Pooling is off so a closed
/// connection releases the file immediately (backups, tests, deletion on Windows).
/// </summary>
public static class SqliteConnections
{
    public static SqliteConnection OpenReadOnly(string path)
    {
        var connection = new SqliteConnection(ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();

        return connection;
    }

    public static SqliteConnection OpenReadWrite(string path)
    {
        var connection = new SqliteConnection(ConnectionString(path, SqliteOpenMode.ReadWriteCreate));
        connection.Open();
        ApplyDefaults(connection);

        return connection;
    }

    private static string ConnectionString(string path, SqliteOpenMode mode)
    {
        return new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = mode,
            Pooling = false,
            ForeignKeys = true,
            DefaultTimeout = 30,
        }.ToString();
    }

    // In WAL mode NORMAL syncs only at checkpoints: a power loss can undo the last commits but never corrupts the
    // file, and the synced data comes back with the next sync.
    private static void ApplyDefaults(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL; PRAGMA busy_timeout = 5000;";
        command.ExecuteNonQuery();
    }
}
