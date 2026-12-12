using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Tells whether anything was committed to the database since a cached result was built. SQLite's
/// <c>PRAGMA data_version</c> on the connection the app holds open changes whenever any other connection commits,
/// and every store writes through a connection of its own, so no write can slip past it.
/// Without a watched connection (tests, tools) there is no version and nothing is cached.
/// </summary>
public sealed class DataVersion
{
    private readonly Lock _lock = new();
    private SqliteConnection? _connection;
    private long _localChanges;

    public void Watch(SqliteConnection connection)
    {
        lock (_lock)
        {
            _connection = connection;
        }
    }

    public void Stop()
    {
        lock (_lock)
        {
            _connection = null;
        }
    }

    /// <summary>For changes outside the database, such as downloaded static data files.</summary>
    public void Bump()
    {
        lock (_lock)
        {
            _localChanges++;
        }
    }

    public long? Current()
    {
        lock (_lock)
        {
            if (_connection is null)
            {
                return null;
            }

            using var command = _connection.CreateCommand();
            command.CommandText = "PRAGMA data_version;";

            // Two counters in one value: SQLite's own stays far below 2^40.
            return ((long)command.ExecuteScalar()! & 0xFF_FFFF_FFFF) | (_localChanges << 40);
        }
    }
}
