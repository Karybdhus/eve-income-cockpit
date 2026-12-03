using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Provenance;

/// <summary>
/// The user's answer to each drop candidate: confirmed (a drop, cost 0) or rejected (no drop). A new answer
/// replaces the old one; candidates without an answer stay open.
/// </summary>
public sealed class DropDecisionStore(string databasePath, TimeProvider clock)
{
    public IReadOnlyDictionary<(int TypeId, DateTimeOffset FirstSeen), (DropCandidate Candidate, bool Confirmed)> Decisions()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT type_id, first_seen, quantity, decision FROM drop_decisions;";
        using var reader = command.ExecuteReader();
        var decisions = new Dictionary<(int, DateTimeOffset), (DropCandidate, bool)>();

        while (reader.Read())
        {
            var candidate = new DropCandidate(reader.GetInt32(0), reader.GetInt64(2), StoredValues.ParseDate(reader.GetString(1)));
            decisions[(candidate.TypeId, candidate.FirstSeen)] = (candidate, reader.GetString(3) == "confirmed");
        }

        return decisions;
    }

    public void Decide(DropCandidate candidate, bool confirmed)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO drop_decisions VALUES ($type, $seen, $quantity, $decision, $at)
            ON CONFLICT (type_id, first_seen) DO UPDATE SET quantity = excluded.quantity, decision = excluded.decision, decided_at = excluded.decided_at;
            """;
        command.Parameters.AddWithValue("$type", candidate.TypeId);
        command.Parameters.AddWithValue("$seen", StoredValues.Format(candidate.FirstSeen));
        command.Parameters.AddWithValue("$quantity", candidate.Quantity);
        command.Parameters.AddWithValue("$decision", confirmed ? "confirmed" : "rejected");
        command.Parameters.AddWithValue("$at", StoredValues.Format(clock.GetUtcNow()));
        command.ExecuteNonQuery();
    }
}
