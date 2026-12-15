using System.Globalization;

using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Loyalty;

/// <summary>
/// The loyalty point snapshots of all characters. A snapshot is stored only when ESI sent a new answer; an unchanged
/// balance needs no second one.
/// </summary>
public sealed class LoyaltyStore(string databasePath)
{
    public void Save(string characterId, DateTimeOffset observedAt, IReadOnlyDictionary<long, long> pointsByCorporation)
    {
        ArgumentNullException.ThrowIfNull(pointsByCorporation);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        var observed = StoredValues.Format(observedAt);

        using (var snapshot = connection.CreateCommand())
        {
            snapshot.CommandText = "INSERT OR IGNORE INTO loyalty_snapshots (character_id, observed_at) VALUES ($character, $observed);";
            snapshot.Parameters.AddWithValue("$character", characterId);
            snapshot.Parameters.AddWithValue("$observed", observed);
            snapshot.ExecuteNonQuery();
        }

        foreach (var (corporationId, points) in pointsByCorporation)
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT OR REPLACE INTO loyalty_points (character_id, observed_at, corporation_id, points)
                VALUES ($character, $observed, $corporation, $points);
                """;
            command.Parameters.AddWithValue("$character", characterId);
            command.Parameters.AddWithValue("$observed", observed);
            command.Parameters.AddWithValue("$corporation", corporationId);
            command.Parameters.AddWithValue("$points", points);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public IReadOnlyList<LoyaltySnapshot> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.character_id, s.observed_at, p.corporation_id, p.points
            FROM loyalty_snapshots s
            LEFT JOIN loyalty_points p ON p.character_id = s.character_id AND p.observed_at = s.observed_at
            ORDER BY s.character_id, s.observed_at;
            """;
        using var reader = command.ExecuteReader();
        var points = new Dictionary<(long Character, string Observed), Dictionary<long, long>>();

        while (reader.Read())
        {
            var key = (long.Parse(reader.GetString(0), CultureInfo.InvariantCulture), reader.GetString(1));
            var balances = points.TryGetValue(key, out var known) ? known : points[key] = [];

            if (!reader.IsDBNull(2))
            {
                balances[reader.GetInt64(2)] = reader.GetInt64(3);
            }
        }

        return points.Select(item => new LoyaltySnapshot(item.Key.Character, StoredValues.ParseDate(item.Key.Observed), item.Value)).ToList();
    }
}
