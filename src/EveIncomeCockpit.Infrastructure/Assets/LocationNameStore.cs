using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Names of stations and solar systems, read once from ESI and kept locally.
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
}
