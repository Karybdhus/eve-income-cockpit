using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Item types and groups read once from ESI and kept locally; CCP rarely changes them.
/// </summary>
public sealed class ItemTypeStore(string databasePath)
{
    public IReadOnlyDictionary<int, ItemType> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT type_id, group_id, category_id, meta_group_id, name_en, name_de FROM item_types;";
        using var reader = command.ExecuteReader();
        var types = new Dictionary<int, ItemType>();

        while (reader.Read())
        {
            var type = new ItemType(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3), reader.GetString(4), reader.GetString(5));
            types[type.TypeId] = type;
        }

        return types;
    }

    public void Save(ItemType type)
    {
        ArgumentNullException.ThrowIfNull(type);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR REPLACE INTO item_types VALUES ($type, $group, $category, $meta, $english, $german);
            """;
        command.Parameters.AddWithValue("$type", type.TypeId);
        command.Parameters.AddWithValue("$group", type.GroupId);
        command.Parameters.AddWithValue("$category", type.CategoryId);
        command.Parameters.AddWithValue("$meta", type.MetaGroupId is { } meta ? meta : DBNull.Value);
        command.Parameters.AddWithValue("$english", type.NameEnglish);
        command.Parameters.AddWithValue("$german", type.NameGerman);
        command.ExecuteNonQuery();
    }

    public int? GroupCategory(int groupId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT category_id FROM item_groups WHERE group_id = $group;";
        command.Parameters.AddWithValue("$group", groupId);

        return command.ExecuteScalar() is long category ? (int)category : null;
    }

    public void SaveGroup(int groupId, int categoryId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO item_groups VALUES ($group, $category);";
        command.Parameters.AddWithValue("$group", groupId);
        command.Parameters.AddWithValue("$category", categoryId);
        command.ExecuteNonQuery();
    }
}
