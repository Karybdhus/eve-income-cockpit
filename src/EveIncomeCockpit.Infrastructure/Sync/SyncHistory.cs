using System.Globalization;

using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// Reads past and current runs for the sync page: the newest run, a page of the history and the state of every
/// source. Read only; SyncRunStore writes.
/// </summary>
public sealed class SyncHistory(string databasePath)
{
    private const string StepColumns = "run_id, character_id, source_id, status, updated_at, error_kind, message, retry_at";

    public int RunCount()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sync_runs;";

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public SyncRunInfo? Latest()
    {
        var runs = Runs(0, 1);

        return runs.Count > 0 ? runs[0] : null;
    }

    /// <summary>Runs newest first, with their steps.</summary>
    public IReadOnlyList<SyncRunInfo> Runs(int skip, int take)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        var runs = ReadRuns(connection, skip, take);

        return runs.Select(run => run with { Steps = ReadSteps(connection, "WHERE run_id = $run", ("$run", run.RunId)) }).ToList();
    }

    /// <summary>The newest step and last success of every source and character that ever ran.</summary>
    public IReadOnlyList<SyncSourceState> SourceStates()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        var latest = ReadSteps(connection,
            "WHERE run_id = (SELECT MAX(run_id) FROM sync_steps AS newer WHERE newer.character_id = sync_steps.character_id AND newer.source_id = sync_steps.source_id)");
        var successes = LastSuccesses(connection);

        return latest
            .Select(step => new SyncSourceState(step, successes.TryGetValue((step.CharacterId, step.SourceId), out var at) ? at : null))
            .ToList();
    }

    private static List<SyncRunInfo> ReadRuns(SqliteConnection connection, int skip, int take)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT run_id, started_at, finished_at FROM sync_runs ORDER BY run_id DESC LIMIT $take OFFSET $skip;";
        command.Parameters.AddWithValue("$take", take);
        command.Parameters.AddWithValue("$skip", skip);

        using var reader = command.ExecuteReader();
        var runs = new List<SyncRunInfo>();

        while (reader.Read())
        {
            runs.Add(new SyncRunInfo(reader.GetInt64(0), Parse(reader.GetString(1)), reader.IsDBNull(2) ? null : Parse(reader.GetString(2)), []));
        }

        return runs;
    }

    /// <summary>Whether the source ever finished for any character, also with an empty answer.</summary>
    public bool EverSucceeded(string sourceId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS (SELECT 1 FROM sync_steps WHERE source_id = $source AND status IN ($success, $partial));";
        command.Parameters.AddWithValue("$source", sourceId);
        command.Parameters.AddWithValue("$success", nameof(SyncStepStatus.Success));
        command.Parameters.AddWithValue("$partial", nameof(SyncStepStatus.Partial));

        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture) == 1;
    }

    /// <summary>The newest run in which each of the sources finished for a character, also with an empty answer.</summary>
    public IReadOnlyDictionary<(string CharacterId, string SourceId), long> LastSuccessfulRuns(IReadOnlyCollection<string> sourceIds)
    {
        ArgumentNullException.ThrowIfNull(sourceIds);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT character_id, source_id, MAX(run_id) FROM sync_steps WHERE status IN ($success, $partial) GROUP BY character_id, source_id;";
        command.Parameters.AddWithValue("$success", nameof(SyncStepStatus.Success));
        command.Parameters.AddWithValue("$partial", nameof(SyncStepStatus.Partial));

        using var reader = command.ExecuteReader();
        var runs = new Dictionary<(string, string), long>();

        while (reader.Read())
        {
            if (sourceIds.Contains(reader.GetString(1)))
            {
                runs[(reader.GetString(0), reader.GetString(1))] = reader.GetInt64(2);
            }
        }

        return runs;
    }

    private static Dictionary<(string, string), DateTimeOffset> LastSuccesses(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT character_id, source_id, MAX(updated_at) FROM sync_steps WHERE status IN ($success, $partial) GROUP BY character_id, source_id;";
        command.Parameters.AddWithValue("$success", nameof(SyncStepStatus.Success));
        command.Parameters.AddWithValue("$partial", nameof(SyncStepStatus.Partial));

        using var reader = command.ExecuteReader();
        var successes = new Dictionary<(string, string), DateTimeOffset>();

        while (reader.Read())
        {
            successes[(reader.GetString(0), reader.GetString(1))] = Parse(reader.GetString(2));
        }

        return successes;
    }

    private static List<SyncStep> ReadSteps(SqliteConnection connection, string where, params (string Name, object Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {StepColumns} FROM sync_steps {where} ORDER BY character_id, rowid;";

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        using var reader = command.ExecuteReader();
        var steps = new List<SyncStep>();

        while (reader.Read())
        {
            steps.Add(new SyncStep(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                Enum.Parse<SyncStepStatus>(reader.GetString(3)),
                Parse(reader.GetString(4)),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.IsDBNull(7) ? null : Parse(reader.GetString(7))));
        }

        return steps;
    }

    private static DateTimeOffset Parse(string value)
    {
        return DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}
