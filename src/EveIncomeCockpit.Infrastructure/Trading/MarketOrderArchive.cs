using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Trading;

/// <summary>
/// Every version of every personal market order ever read, open or closed. Versions are only added, never
/// changed, so broker fees stay bound to the order version issued in their second.
/// </summary>
public sealed class MarketOrderArchive(string databasePath)
{
    public void Save(string characterId, IReadOnlyCollection<MarketOrder> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var order in orders)
        {
            Insert(connection, characterId, order);
        }

        transaction.Commit();
    }

    public IReadOnlyList<PlacedOrder> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT character_id, order_id, issued, type_id, location_id, is_buy, price, volume_total FROM market_order_archive;
            """;
        using var reader = command.ExecuteReader();
        var orders = new List<PlacedOrder>();

        while (reader.Read())
        {
            orders.Add(new PlacedOrder(
                long.Parse(reader.GetString(0), CultureInfo.InvariantCulture), reader.GetInt64(1), StoredValues.ParseDate(reader.GetString(2)),
                reader.GetInt32(3), reader.GetInt64(4), reader.GetInt64(5) == 1, StoredValues.ParseDecimal(reader.GetString(6)), reader.GetInt64(7)));
        }

        return orders;
    }

    internal static void Insert(SqliteConnection connection, string characterId, MarketOrder order)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO market_order_archive VALUES ($character, $order, $issued, $type, $location, $buy, $price, $total);
            """;
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$order", order.OrderId);
        command.Parameters.AddWithValue("$issued", StoredValues.Format(order.Issued));
        command.Parameters.AddWithValue("$type", order.TypeId);
        command.Parameters.AddWithValue("$location", order.LocationId);
        command.Parameters.AddWithValue("$buy", order.IsBuyOrder ? 1 : 0);
        command.Parameters.AddWithValue("$price", StoredValues.Format(order.Price));
        command.Parameters.AddWithValue("$total", order.VolumeTotal);
        command.ExecuteNonQuery();
    }
}
