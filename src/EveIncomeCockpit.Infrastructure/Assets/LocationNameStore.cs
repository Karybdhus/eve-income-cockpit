using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Names of stations, structures and solar systems, read once from ESI and kept locally, and the structures a
/// character was refused.
/// </summary>
public sealed class LocationNameStore(string databasePath)
{
    public IReadOnlyDictionary<long, string> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT location_id, name FROM location_names;";
        using var reader = command.ExecuteReader();
        var names = new Dictionary<long, string>();

        while (reader.Read())
        {
            names[reader.GetInt64(0)] = reader.GetString(1);
        }

        return names;
    }

    public void Save(long locationId, string name)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO location_names VALUES ($location, $name);";
        command.Parameters.AddWithValue("$location", locationId);
        command.Parameters.AddWithValue("$name", name);
        command.ExecuteNonQuery();
    }

    public void SaveMiss(long locationId, string characterId, DateTimeOffset at)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO structure_name_misses VALUES ($location, $character, $at);";
        command.Parameters.AddWithValue("$location", locationId);
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$at", StoredValues.Format(at));
        command.ExecuteNonQuery();
    }

    /// <summary>Structures the character was refused at or after the given moment.</summary>
    public IReadOnlySet<long> MissedSince(string characterId, DateTimeOffset since)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT location_id FROM structure_name_misses WHERE character_id = $character AND missed_at >= $since;";
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$since", StoredValues.Format(since));
        using var reader = command.ExecuteReader();
        var missed = new HashSet<long>();

        while (reader.Read())
        {
            missed.Add(reader.GetInt64(0));
        }

        return missed;
    }
}
