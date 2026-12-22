using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Provenance;

/// <summary>
/// The user's answer to each drop candidate: confirmed (a drop) or rejected (no drop, such as goods from an own
/// character), and for a confirmed one what was paid for it (0 for a gift). A new answer replaces the old one.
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

    /// <summary>What the user said was paid for a candidate in total; 0 marks a gift.</summary>
    public IReadOnlyDictionary<(int TypeId, DateTimeOffset FirstSeen), decimal> Prices()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT type_id, first_seen, total_price FROM drop_prices;";
        using var reader = command.ExecuteReader();
        var prices = new Dictionary<(int, DateTimeOffset), decimal>();

        while (reader.Read())
        {
            prices[(reader.GetInt32(0), StoredValues.ParseDate(reader.GetString(1)))] = StoredValues.ParseDecimal(reader.GetString(2));
        }

        return prices;
    }

    /// <summary>Confirms the candidate and stores what was paid for it in total; 0 marks a gift.</summary>
    public void SetPrice(DropCandidate candidate, decimal totalPrice)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentOutOfRangeException.ThrowIfNegative(totalPrice);

        Decide(candidate, confirmed: true);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO drop_prices VALUES ($type, $seen, $price, $at)
            ON CONFLICT (type_id, first_seen) DO UPDATE SET total_price = excluded.total_price, decided_at = excluded.decided_at;
            """;
        command.Parameters.AddWithValue("$type", candidate.TypeId);
        command.Parameters.AddWithValue("$seen", StoredValues.Format(candidate.FirstSeen));
        command.Parameters.AddWithValue("$price", StoredValues.Format(totalPrice));
        command.Parameters.AddWithValue("$at", StoredValues.Format(clock.GetUtcNow()));
        command.ExecuteNonQuery();
    }
}
