using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Reads and writes the permanent efficiency sightings of blueprint items.
/// </summary>
internal static class BlueprintEfficiencyRows
{
    public static void Record(SqliteConnection connection, OwnedBlueprint blueprint, DateTimeOffset seenAt)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO blueprint_efficiencies VALUES ($item, $type, $me, $te, $copy, $seen, $seen)
            ON CONFLICT (item_id, material_efficiency, time_efficiency) DO UPDATE SET last_seen = MAX(last_seen, excluded.last_seen);
            """;
        command.Parameters.AddWithValue("$item", blueprint.ItemId);
        command.Parameters.AddWithValue("$type", blueprint.TypeId);
        command.Parameters.AddWithValue("$me", blueprint.MaterialEfficiency);
        command.Parameters.AddWithValue("$te", blueprint.TimeEfficiency);
        command.Parameters.AddWithValue("$copy", blueprint.IsCopy ? 1 : 0);
        command.Parameters.AddWithValue("$seen", StoredValues.Format(seenAt));
        command.ExecuteNonQuery();
    }

    public static Dictionary<long, IReadOnlyList<EfficiencySighting>> ReadAll(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT item_id, material_efficiency, time_efficiency, is_copy, first_seen, last_seen FROM blueprint_efficiencies ORDER BY item_id, first_seen;
            """;
        using var reader = command.ExecuteReader();
        var sightings = new List<EfficiencySighting>();

        while (reader.Read())
        {
            sightings.Add(new EfficiencySighting(reader.GetInt64(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt64(3) == 1,
                StoredValues.ParseDate(reader.GetString(4)), StoredValues.ParseDate(reader.GetString(5))));
        }

        return sightings.GroupBy(sighting => sighting.ItemId).ToDictionary(group => group.Key, group => (IReadOnlyList<EfficiencySighting>)group.ToList());
    }
}
