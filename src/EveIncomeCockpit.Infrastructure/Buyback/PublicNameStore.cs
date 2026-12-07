using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>Public names of characters outside the user's own, such as the issuers of buyback contracts.</summary>
public sealed class PublicNameStore(string databasePath)
{
    public IReadOnlyDictionary<long, string> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name FROM public_names;";
        using var reader = command.ExecuteReader();
        var names = new Dictionary<long, string>();

        while (reader.Read())
        {
            names[reader.GetInt64(0)] = reader.GetString(1);
        }

        return names;
    }

    public void Save(long id, string name)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO public_names VALUES ($id, $name);";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$name", name);
        command.ExecuteNonQuery();
    }
}
