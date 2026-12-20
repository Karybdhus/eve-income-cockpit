using System.Globalization;

using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// Persists sync runs and their steps, so an interrupted or paused run can be continued later.
/// </summary>
public sealed class SyncRunStore(string databasePath, TimeProvider clock)
{
    private const string StepColumns = "run_id, character_id, source_id, status, updated_at, error_kind, message, retry_at";

    /// <summary>The newest run that still has steps to continue, if any.</summary>
    public long? OpenRunId()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT run_id FROM sync_runs WHERE finished_at IS NULL ORDER BY run_id DESC LIMIT 1;";

        return command.ExecuteScalar() is long runId ? runId : null;
    }

    public long StartRun(IReadOnlyList<PlannedStep> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        var runId = InsertRun(connection);

        foreach (var step in steps)
        {
            InsertStep(connection, runId, step);
        }

        transaction.Commit();

        return runId;
    }

    /// <summary>
    /// Brings an open run up to the current plan: modules and characters added since it started get their steps, and
    /// a source whose scope was granted meanwhile becomes pending. Finished and waiting steps keep their state.
    /// </summary>
    public void MergePlan(long runId, IReadOnlyList<PlannedStep> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var step in steps)
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO sync_steps (run_id, character_id, source_id, status, updated_at)
                VALUES ($run, $character, $source, $status, $now)
                ON CONFLICT (run_id, character_id, source_id) DO UPDATE SET status = excluded.status, updated_at = excluded.updated_at
                WHERE sync_steps.status = $scopeMissing AND excluded.status = $pending;
                """;
            command.Parameters.AddWithValue("$run", runId);
            command.Parameters.AddWithValue("$character", step.CharacterId);
            command.Parameters.AddWithValue("$source", step.SourceId);
            command.Parameters.AddWithValue("$status", step.Status.ToString());
            command.Parameters.AddWithValue("$now", Format(clock.GetUtcNow()));
            command.Parameters.AddWithValue("$scopeMissing", nameof(SyncStepStatus.ScopeMissing));
            command.Parameters.AddWithValue("$pending", nameof(SyncStepStatus.Pending));
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public IReadOnlyList<SyncStep> Steps(long runId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {StepColumns} FROM sync_steps WHERE run_id = $run ORDER BY character_id, source_id;";
        command.Parameters.AddWithValue("$run", runId);

        using var reader = command.ExecuteReader();
        var steps = new List<SyncStep>();

        while (reader.Read())
        {
            steps.Add(ReadStep(reader));
        }

        return steps;
    }

    public void UpdateStep(long runId, string characterId, string sourceId, SyncStepUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE sync_steps SET status = $status, updated_at = $now, error_kind = $kind, message = $message, retry_at = $retry
            WHERE run_id = $run AND character_id = $character AND source_id = $source;
            """;
        command.Parameters.AddWithValue("$status", update.Status.ToString());
        command.Parameters.AddWithValue("$now", Format(clock.GetUtcNow()));
        command.Parameters.AddWithValue("$kind", (object?)update.ErrorKind ?? DBNull.Value);
        command.Parameters.AddWithValue("$message", (object?)update.Message ?? DBNull.Value);
        command.Parameters.AddWithValue("$retry", update.RetryAt is { } retry ? Format(retry) : DBNull.Value);
        command.Parameters.AddWithValue("$run", runId);
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$source", sourceId);
        command.ExecuteNonQuery();
    }

    /// <summary>Steps of an open run that read their data before <paramref name="cutoff"/> become pending again.</summary>
    /// <summary>Makes the named sources of an open run pending again where they were read before the cutoff.</summary>
    public void ReopenReadBefore(long runId, DateTimeOffset cutoff, IEnumerable<string> sourceIds)
    {
        ArgumentNullException.ThrowIfNull(sourceIds);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE sync_steps SET status = $pending, updated_at = $now
            WHERE run_id = $run AND source_id = $source AND status IN ($success, $partial) AND updated_at < $cutoff;
            """;

        foreach (var sourceId in sourceIds)
        {
            command.Parameters.Clear();
            command.Parameters.AddWithValue("$pending", nameof(SyncStepStatus.Pending));
            command.Parameters.AddWithValue("$success", nameof(SyncStepStatus.Success));
            command.Parameters.AddWithValue("$partial", nameof(SyncStepStatus.Partial));
            command.Parameters.AddWithValue("$now", Format(clock.GetUtcNow()));
            command.Parameters.AddWithValue("$run", runId);
            command.Parameters.AddWithValue("$source", sourceId);
            command.Parameters.AddWithValue("$cutoff", Format(cutoff));
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    /// <summary>After a restart nothing is running anymore: running steps become interrupted.</summary>
    public void InterruptRunningSteps()
    {
        Execute(
            "UPDATE sync_steps SET status = $interrupted, updated_at = $now WHERE status = $running;",
            ("$interrupted", nameof(SyncStepStatus.Interrupted)),
            ("$running", nameof(SyncStepStatus.Running)),
            ("$now", Format(clock.GetUtcNow())));
    }

    public void FinishRun(long runId)
    {
        Execute(
            "UPDATE sync_runs SET finished_at = $now WHERE run_id = $run;",
            ("$now", Format(clock.GetUtcNow())),
            ("$run", runId));
    }

    public void RecordCompleteSync(string characterId)
    {
        Execute(
            """
            INSERT INTO character_sync VALUES ($character, $now)
            ON CONFLICT (character_id) DO UPDATE SET last_complete_sync_at = excluded.last_complete_sync_at;
            """,
            ("$character", characterId),
            ("$now", Format(clock.GetUtcNow())));
    }

    public DateTimeOffset? LastCompleteSync(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT last_complete_sync_at FROM character_sync WHERE character_id = $character;";
        command.Parameters.AddWithValue("$character", characterId);

        return command.ExecuteScalar() is string stored ? Parse(stored) : null;
    }

    private long InsertRun(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO sync_runs (started_at) VALUES ($now) RETURNING run_id;";
        command.Parameters.AddWithValue("$now", Format(clock.GetUtcNow()));

        return (long)command.ExecuteScalar()!;
    }

    private void InsertStep(SqliteConnection connection, long runId, PlannedStep step)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO sync_steps (run_id, character_id, source_id, status, updated_at)
            VALUES ($run, $character, $source, $status, $now);
            """;
        command.Parameters.AddWithValue("$run", runId);
        command.Parameters.AddWithValue("$character", step.CharacterId);
        command.Parameters.AddWithValue("$source", step.SourceId);
        command.Parameters.AddWithValue("$status", step.Status.ToString());
        command.Parameters.AddWithValue("$now", Format(clock.GetUtcNow()));
        command.ExecuteNonQuery();
    }

    private void Execute(string sql, params (string Name, object Value)[] parameters)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        command.ExecuteNonQuery();
    }

    private static SyncStep ReadStep(SqliteDataReader reader)
    {
        return new SyncStep(
            RunId: reader.GetInt64(0),
            CharacterId: reader.GetString(1),
            SourceId: reader.GetString(2),
            Status: Enum.Parse<SyncStepStatus>(reader.GetString(3)),
            UpdatedAt: Parse(reader.GetString(4)),
            ErrorKind: reader.IsDBNull(5) ? null : reader.GetString(5),
            Message: reader.IsDBNull(6) ? null : reader.GetString(6),
            RetryAt: reader.IsDBNull(7) ? null : Parse(reader.GetString(7)));
    }

    private static string Format(DateTimeOffset value)
    {
        return value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
    }

    private static DateTimeOffset Parse(string value)
    {
        return DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}
