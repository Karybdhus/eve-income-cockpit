using System.Text.Json;

using EveIncomeCockpit.Core.Sessions;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Sessions;

/// <summary>
/// The user's sessions. Ending is idempotent: a session already ended keeps its first end.
/// </summary>
public sealed class SessionStore(string databasePath)
{
    public long Add(ActivitySession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO activity_sessions (name, started_at, ended_at, members) VALUES ($name, $start, $end, $members);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$name", session.Name);
        command.Parameters.AddWithValue("$start", StoredValues.Format(session.Start));
        command.Parameters.AddWithValue("$end", session.End is { } end ? StoredValues.Format(end) : DBNull.Value);
        command.Parameters.AddWithValue("$members", JsonSerializer.Serialize(session.Members));

        return (long)command.ExecuteScalar()!;
    }

    public void End(long sessionId, DateTimeOffset at)
    {
        Execute("UPDATE activity_sessions SET ended_at = $end WHERE session_id = $id AND ended_at IS NULL;",
            ("$id", sessionId), ("$end", StoredValues.Format(at)));
    }

    public void Delete(long sessionId)
    {
        Execute("DELETE FROM activity_sessions WHERE session_id = $id;", ("$id", sessionId));
    }

    /// <summary>All sessions, newest first.</summary>
    public IReadOnlyList<ActivitySession> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT session_id, name, started_at, ended_at, members FROM activity_sessions ORDER BY started_at DESC, session_id DESC;";
        using var reader = command.ExecuteReader();
        var sessions = new List<ActivitySession>();

        while (reader.Read())
        {
            sessions.Add(new ActivitySession(
                reader.GetInt64(0), reader.GetString(1), StoredValues.ParseDate(reader.GetString(2)),
                reader.IsDBNull(3) ? null : StoredValues.ParseDate(reader.GetString(3)),
                JsonSerializer.Deserialize<List<long>>(reader.GetString(4)) ?? []));
        }

        return sessions;
    }

    private void Execute(string sql, params (string Name, object Value)[] parameters)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        command.ExecuteNonQuery();
    }
}
