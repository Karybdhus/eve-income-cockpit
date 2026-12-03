using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Finds the order each market transaction filled: character, item, location, side and exact price match a
/// version of the order issued before the transaction (the latest such version).
/// </summary>
public static class OrderFills
{
    /// <summary>The order version each transaction filled, by owner and transaction id.</summary>
    public static IReadOnlyDictionary<(long Owner, long TransactionId), PlacedOrder> Match(
        IEnumerable<PlacedOrder> orders, IEnumerable<WalletTransaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(transactions);

        var candidates = orders.ToLookup(order => (order.CharacterId, order.TypeId, order.LocationId, order.IsBuy, order.Price));
        var filled = new Dictionary<(long, long), PlacedOrder>();

        foreach (var row in transactions)
        {
            var order = candidates[(row.OwnerCharacterId, row.TypeId, row.LocationId, row.IsBuy, row.UnitPrice)]
                .Where(version => version.Issued <= row.Date)
                .MaxBy(version => version.Issued);

            if (order is not null)
            {
                filled[(row.OwnerCharacterId, row.TransactionId)] = order;
            }
        }

        return filled;
    }

    public static IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> PlacedAt(
        IEnumerable<PlacedOrder> orders, IEnumerable<WalletTransaction> transactions)
    {
        var versions = orders.ToList();

        return PlacedAt(versions, Match(versions, transactions));
    }

    /// <summary>
    /// When the order each transaction filled was first placed, so a sale after a scan can be traced to units
    /// listed before it.
    /// </summary>
    public static IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> PlacedAt(
        IEnumerable<PlacedOrder> orders, IReadOnlyDictionary<(long Owner, long TransactionId), PlacedOrder> fills)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(fills);

        var firstPlaced = orders
            .GroupBy(order => (order.CharacterId, order.OrderId))
            .ToDictionary(group => group.Key, group => group.Min(order => order.Issued));

        return fills.ToDictionary(fill => fill.Key, fill => firstPlaced[(fill.Value.CharacterId, fill.Value.OrderId)]);
    }
}
