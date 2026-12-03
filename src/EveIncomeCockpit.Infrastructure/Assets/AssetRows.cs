using EveIncomeCockpit.Core.Assets;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Maps asset rows to and from the versioned asset table.
/// </summary>
internal static class AssetRows
{
    public static void InsertItems(SqliteConnection connection, string characterId, IEnumerable<AssetItem> items, long scanId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO asset_items VALUES ($character, $item, $type, $location, $kind, $flag, $quantity,
                $singleton, $copy, $scan, NULL);
            """;

        foreach (var item in items)
        {
            command.Parameters.Clear();
            command.Parameters.AddWithValue("$character", characterId);
            command.Parameters.AddWithValue("$item", item.ItemId);
            command.Parameters.AddWithValue("$type", item.TypeId);
            command.Parameters.AddWithValue("$location", item.LocationId);
            command.Parameters.AddWithValue("$kind", item.LocationKind.ToString());
            command.Parameters.AddWithValue("$flag", item.LocationFlag);
            command.Parameters.AddWithValue("$quantity", item.Quantity);
            command.Parameters.AddWithValue("$singleton", item.IsSingleton ? 1 : 0);
            command.Parameters.AddWithValue("$copy", item.IsBlueprintCopy ? 1 : 0);
            command.Parameters.AddWithValue("$scan", scanId);
            command.ExecuteNonQuery();
        }
    }

    public static void CloseItems(SqliteConnection connection, string characterId, IEnumerable<long> itemIds, long scanId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE asset_items SET removed_scan_id = $scan
            WHERE character_id = $character AND item_id = $item AND removed_scan_id IS NULL;
            """;

        foreach (var itemId in itemIds)
        {
            command.Parameters.Clear();
            command.Parameters.AddWithValue("$scan", scanId);
            command.Parameters.AddWithValue("$character", characterId);
            command.Parameters.AddWithValue("$item", itemId);
            command.ExecuteNonQuery();
        }
    }

    public static List<AssetItem> ReadItems(SqliteCommand command)
    {
        using var reader = command.ExecuteReader();
        var items = new List<AssetItem>();

        while (reader.Read())
        {
            items.Add(new AssetItem(
                reader.GetInt64(0),
                reader.GetInt32(1),
                reader.GetInt64(2),
                Enum.Parse<AssetLocationKind>(reader.GetString(3)),
                reader.GetString(4),
                reader.GetInt64(5),
                reader.GetInt64(6) == 1,
                reader.GetInt64(7) == 1));
        }

        return items;
    }
}
