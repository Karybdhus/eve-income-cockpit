using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// The current blueprint library per character. Each successful read replaces the character's list, so a sold
/// or consumed blueprint disappears; a failed read leaves the last list in place.
/// </summary>
public sealed class BlueprintStore(string databasePath)
{
    public void Replace(string characterId, DateTimeOffset readAt, IReadOnlyCollection<OwnedBlueprint> blueprints)
    {
        ArgumentNullException.ThrowIfNull(blueprints);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        Execute(connection, "DELETE FROM blueprints WHERE character_id = $character;", characterId);

        foreach (var blueprint in blueprints)
        {
            Insert(connection, characterId, blueprint);
            BlueprintEfficiencyRows.Record(connection, blueprint, readAt);
        }

        using var scan = connection.CreateCommand();
        scan.CommandText = "INSERT OR REPLACE INTO blueprint_scans VALUES ($character, $read);";
        scan.Parameters.AddWithValue("$character", characterId);
        scan.Parameters.AddWithValue("$read", StoredValues.Format(readAt));
        scan.ExecuteNonQuery();
        transaction.Commit();
    }

    /// <summary>Every character's library; characters never read are missing, which is unknown, not empty.</summary>
    /// <summary>Every efficiency each blueprint item was ever seen with, by item id.</summary>
    public IReadOnlyDictionary<long, IReadOnlyList<EfficiencySighting>> Sightings()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);

        return BlueprintEfficiencyRows.ReadAll(connection);
    }

    /// <summary>Blueprint types in the character's library, so names can be looked up.</summary>
    public IReadOnlyList<int> TypesOf(string characterId)
    {
        return All().GetValueOrDefault(characterId, []).Select(blueprint => blueprint.TypeId).Distinct().ToList();
    }

    public IReadOnlyDictionary<string, IReadOnlyList<OwnedBlueprint>> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.character_id, b.item_id, b.type_id, b.location_id, b.location_flag, b.quantity, b.material_efficiency, b.time_efficiency, b.runs
            FROM blueprint_scans s LEFT JOIN blueprints b ON b.character_id = s.character_id ORDER BY s.character_id, b.item_id;
            """;
        using var reader = command.ExecuteReader();
        var libraries = new Dictionary<string, List<OwnedBlueprint>>(StringComparer.Ordinal);

        while (reader.Read())
        {
            var library = libraries.TryGetValue(reader.GetString(0), out var known) ? known : libraries[reader.GetString(0)] = [];

            if (!reader.IsDBNull(1))
            {
                library.Add(new OwnedBlueprint(reader.GetInt64(1), reader.GetInt32(2), reader.GetInt64(3), reader.GetString(4),
                    reader.GetInt32(5), reader.GetInt32(6), reader.GetInt32(7), reader.GetInt32(8)));
            }
        }

        return libraries.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<OwnedBlueprint>)pair.Value, StringComparer.Ordinal);
    }

    private static void Insert(SqliteConnection connection, string characterId, OwnedBlueprint blueprint)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO blueprints VALUES ($character, $item, $type, $location, $flag, $quantity, $me, $te, $runs);";
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$item", blueprint.ItemId);
        command.Parameters.AddWithValue("$type", blueprint.TypeId);
        command.Parameters.AddWithValue("$location", blueprint.LocationId);
        command.Parameters.AddWithValue("$flag", blueprint.LocationFlag);
        command.Parameters.AddWithValue("$quantity", blueprint.Quantity);
        command.Parameters.AddWithValue("$me", blueprint.MaterialEfficiency);
        command.Parameters.AddWithValue("$te", blueprint.TimeEfficiency);
        command.Parameters.AddWithValue("$runs", blueprint.Runs);
        command.ExecuteNonQuery();
    }

    private static void Execute(SqliteConnection connection, string sql, string characterId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$character", characterId);
        command.ExecuteNonQuery();
    }
}
