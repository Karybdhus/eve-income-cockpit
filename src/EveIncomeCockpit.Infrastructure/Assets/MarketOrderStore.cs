using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Trading;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// The open personal market orders of each character as last read. Every successful read replaces them
/// completely and records when they were confirmed; a failed read leaves the old state and its old time.
/// </summary>
public sealed class MarketOrderStore(string databasePath)
{
    /// <param name="characterId">The owner of the orders.</param>
    /// <param name="confirmedAt">When the orders were read.</param>
    /// <param name="orders">All open orders of the character.</param>
    /// <param name="builtAt">When ESI built the list, if that was earlier than the read.</param>
    public void Replace(string characterId, DateTimeOffset confirmedAt, IReadOnlyCollection<MarketOrder> orders, DateTimeOffset? builtAt = null)
    {
        ArgumentNullException.ThrowIfNull(orders);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        Execute(connection, "DELETE FROM market_orders WHERE character_id = $character;", characterId);

        foreach (var order in orders)
        {
            Insert(connection, characterId, order);
            MarketOrderArchive.Insert(connection, characterId, order);
            OrderReadingStore.Insert(connection, characterId, builtAt ?? confirmedAt, order);
        }

        Confirm(connection, characterId, confirmedAt);
        transaction.Commit();
    }

    /// <summary>The stored orders and when they were confirmed, or null if they were never read.</summary>
    public (IReadOnlyList<MarketOrder> Orders, DateTimeOffset ConfirmedAt)? Current(string characterId)
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT confirmed_at FROM market_order_scans WHERE character_id = $character;";
        command.Parameters.AddWithValue("$character", characterId);

        return command.ExecuteScalar() is string confirmed
            ? (ReadOrders(connection, characterId), StoredValues.ParseDate(confirmed))
            : null;
    }

    private static List<MarketOrder> ReadOrders(SqliteConnection connection, string characterId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT order_id, type_id, location_id, is_buy, price, volume_remain, volume_total, escrow, issued
            FROM market_orders WHERE character_id = $character ORDER BY order_id;
            """;
        command.Parameters.AddWithValue("$character", characterId);
        using var reader = command.ExecuteReader();
        var orders = new List<MarketOrder>();

        while (reader.Read())
        {
            orders.Add(new MarketOrder(reader.GetInt64(0), reader.GetInt32(1), reader.GetInt64(2), reader.GetInt64(3) == 1,
                StoredValues.ParseDecimal(reader.GetString(4)), reader.GetInt64(5), reader.GetInt64(6),
                reader.IsDBNull(7) ? null : StoredValues.ParseDecimal(reader.GetString(7)), StoredValues.ParseDate(reader.GetString(8))));
        }

        return orders;
    }

    private static void Insert(SqliteConnection connection, string characterId, MarketOrder order)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO market_orders VALUES ($character, $order, $type, $location, $buy, $price, $remain, $total, $escrow, $issued);
            """;
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$order", order.OrderId);
        command.Parameters.AddWithValue("$type", order.TypeId);
        command.Parameters.AddWithValue("$location", order.LocationId);
        command.Parameters.AddWithValue("$buy", order.IsBuyOrder ? 1 : 0);
        command.Parameters.AddWithValue("$price", StoredValues.Format(order.Price));
        command.Parameters.AddWithValue("$remain", order.VolumeRemain);
        command.Parameters.AddWithValue("$total", order.VolumeTotal);
        command.Parameters.AddWithValue("$escrow", order.Escrow is { } escrow ? StoredValues.Format(escrow) : DBNull.Value);
        command.Parameters.AddWithValue("$issued", StoredValues.Format(order.Issued));
        command.ExecuteNonQuery();
    }

    private static void Confirm(SqliteConnection connection, string characterId, DateTimeOffset confirmedAt)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO market_order_scans VALUES ($character, $confirmed)
            ON CONFLICT (character_id) DO UPDATE SET confirmed_at = MAX(confirmed_at, excluded.confirmed_at);
            """;
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$confirmed", StoredValues.Format(confirmedAt));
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
