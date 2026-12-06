using System.Globalization;

using EveIncomeCockpit.Core.Mining;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Mining;

/// <summary>
/// The local mining ledger of all characters. Each read replaces the buckets it lists and keeps older ones.
/// </summary>
public sealed class MiningLedgerStore(string databasePath)
{
    private const string DateFormat = "yyyy-MM-dd";

    public void SaveObserved(string characterId, DateTimeOffset seenAt, IReadOnlyCollection<MiningEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var entry in entries)
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT OR REPLACE INTO mining_ledger (character_id, date, solar_system_id, type_id, quantity, last_seen)
                VALUES ($character, $date, $system, $type, $quantity, $seen);
                """;
            command.Parameters.AddWithValue("$character", characterId);
            command.Parameters.AddWithValue("$date", entry.Date.ToString(DateFormat, CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$system", entry.SolarSystemId);
            command.Parameters.AddWithValue("$type", entry.TypeId);
            command.Parameters.AddWithValue("$quantity", entry.Quantity);
            command.Parameters.AddWithValue("$seen", StoredValues.Format(seenAt));
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public IReadOnlyList<MiningEntry> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT character_id, date, solar_system_id, type_id, quantity FROM mining_ledger ORDER BY date, character_id;";
        using var reader = command.ExecuteReader();
        var entries = new List<MiningEntry>();

        while (reader.Read())
        {
            entries.Add(new MiningEntry(
                long.Parse(reader.GetString(0), CultureInfo.InvariantCulture),
                DateOnly.ParseExact(reader.GetString(1), DateFormat, CultureInfo.InvariantCulture),
                reader.GetInt64(2),
                reader.GetInt32(3),
                reader.GetInt64(4)));
        }

        return entries;
    }

    /// <summary>Ore types of the character, so names and prices can be looked up.</summary>
    public IReadOnlyList<int> TypesOf(string characterId)
    {
        var id = long.Parse(characterId, CultureInfo.InvariantCulture);

        return All().Where(entry => entry.CharacterId == id).Select(entry => entry.TypeId).Distinct().ToList();
    }

    public IReadOnlyList<long> SystemsOf(string characterId)
    {
        var id = long.Parse(characterId, CultureInfo.InvariantCulture);

        return All().Where(entry => entry.CharacterId == id).Select(entry => entry.SolarSystemId).Distinct().ToList();
    }
}
