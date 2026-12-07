using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Names of stations, structures and solar systems, read once from ESI and kept locally, the type and system of
/// player structures with the security of their systems, and the structures a character was refused.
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

    /// <summary>Saves the name of a structure together with its type and system.</summary>
    public void SaveStructure(long structureId, string name, int? typeId, long solarSystemId)
    {
        Save(structureId, name);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO structure_facts VALUES ($structure, $type, $system);";
        command.Parameters.AddWithValue("$structure", structureId);
        command.Parameters.AddWithValue("$type", typeId is { } type ? type : DBNull.Value);
        command.Parameters.AddWithValue("$system", solarSystemId);
        command.ExecuteNonQuery();
    }

    public IReadOnlyDictionary<long, StructureFacts> StructureFacts()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT structure_id, type_id, solar_system_id FROM structure_facts;";
        using var reader = command.ExecuteReader();
        var facts = new Dictionary<long, StructureFacts>();

        while (reader.Read())
        {
            facts[reader.GetInt64(0)] = new StructureFacts(reader.IsDBNull(1) ? null : reader.GetInt32(1), reader.GetInt64(2));
        }

        return facts;
    }

    /// <summary>Saves the name of a solar system together with its security status.</summary>
    public void SaveSystem(long systemId, string name, decimal security)
    {
        Save(systemId, name);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO system_security VALUES ($system, $security);";
        command.Parameters.AddWithValue("$system", systemId);
        command.Parameters.AddWithValue("$security", StoredValues.Format(security));
        command.ExecuteNonQuery();
    }

    public IReadOnlyDictionary<long, decimal> Securities()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT system_id, security_status FROM system_security;";
        using var reader = command.ExecuteReader();
        var securities = new Dictionary<long, decimal>();

        while (reader.Read())
        {
            securities[reader.GetInt64(0)] = StoredValues.ParseDecimal(reader.GetString(1));
        }

        return securities;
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

/// <summary>What CCP tells about a player structure besides its name; the type may be missing.</summary>
public sealed record StructureFacts(int? TypeId, long SolarSystemId);
