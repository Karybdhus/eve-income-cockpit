using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.Infrastructure.Trading;

/// <summary>
/// The units left, range and state of every personal market order over time. A reading that repeats the last one only
/// moves its last-seen time, so an order that does not trade needs no new row per sync.
/// </summary>
public sealed class OrderReadingStore(string databasePath)
{
    public void Save(string characterId, DateTimeOffset readAt, IReadOnlyCollection<MarketOrder> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var order in orders)
        {
            Insert(connection, characterId, readAt, order);
        }

        transaction.Commit();
    }

    public IReadOnlyList<OrderReading> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT character_id, order_id, state, volume_remain, order_range, first_seen, last_seen FROM market_order_readings;
            """;
        using var reader = command.ExecuteReader();
        var readings = new List<OrderReading>();

        while (reader.Read())
        {
            readings.Add(new OrderReading(
                long.Parse(reader.GetString(0), CultureInfo.InvariantCulture), reader.GetInt64(1), ParseState(reader.GetString(2)), reader.GetInt64(3),
                reader.IsDBNull(4) ? null : reader.GetString(4), StoredValues.ParseDate(reader.GetString(5)), StoredValues.ParseDate(reader.GetString(6))));
        }

        return readings;
    }

    // A closed order never changes again, so the hourly history does not rewrite it.
    internal static void Insert(SqliteConnection connection, string characterId, DateTimeOffset readAt, MarketOrder order)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO market_order_readings VALUES ($character, $order, $state, $remain, $range, $read, $read)
            ON CONFLICT (character_id, order_id, state, volume_remain) DO UPDATE SET
                last_seen = MAX(last_seen, excluded.last_seen),
                order_range = COALESCE(excluded.order_range, order_range)
            WHERE excluded.state = 'open';
            """;
        command.Parameters.AddWithValue("$character", characterId);
        command.Parameters.AddWithValue("$order", order.OrderId);
        command.Parameters.AddWithValue("$state", Format(order.State));
        command.Parameters.AddWithValue("$remain", order.VolumeRemain);
        command.Parameters.AddWithValue("$range", (object?)order.Range ?? DBNull.Value);
        command.Parameters.AddWithValue("$read", StoredValues.Format(readAt));
        command.ExecuteNonQuery();
    }

    private static string Format(MarketOrderState state)
    {
        return state switch
        {
            MarketOrderState.Open => "open",
            MarketOrderState.Cancelled => "cancelled",
            MarketOrderState.Expired => "expired",
            _ => throw new ArgumentOutOfRangeException(nameof(state)),
        };
    }

    private static MarketOrderState ParseState(string state)
    {
        return state switch
        {
            "open" => MarketOrderState.Open,
            "cancelled" => MarketOrderState.Cancelled,
            "expired" => MarketOrderState.Expired,
            _ => throw new InvalidDataException("Stored order reading with an unknown state."),
        };
    }
}
