using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Finds the order each market transaction filled. For a sale character, item, location and exact price match a version of
/// the order issued before the transaction (the latest such version). A purchase follows <see cref="BuyOrderFills"/>,
/// because a buy order also fills at other stations.
/// </summary>
public static class OrderFills
{
    /// <summary>The order version each transaction filled, by owner and transaction id.</summary>
    /// <param name="orders">Every known version of the orders.</param>
    /// <param name="transactions">The market transactions.</param>
    /// <param name="instantPurchases">Purchases from other players' sell orders (<see cref="InstantPurchases"/>): they filled no own order.</param>
    /// <param name="readings">Units left, range and state of the orders over time, as far as they were read.</param>
    public static IReadOnlyDictionary<(long Owner, long TransactionId), PlacedOrder> Match(
        IEnumerable<PlacedOrder> orders,
        IEnumerable<WalletTransaction> transactions,
        IReadOnlySet<(long Owner, long TransactionId)>? instantPurchases = null,
        IEnumerable<OrderReading>? readings = null)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(transactions);

        var versions = orders.ToLookup(order => order.IsBuy);
        var rows = transactions.ToLookup(row => row.IsBuy);
        var waiting = rows[true].Where(row => instantPurchases?.Contains((row.OwnerCharacterId, row.TransactionId)) != true);

        return MatchSales(versions[false], rows[false])
            .Concat(BuyOrderFills.Match(versions[true], waiting, readings ?? []))
            .ToDictionary(fill => (fill.Item1.OwnerCharacterId, fill.Item1.TransactionId), fill => fill.Item2);
    }

    private static IEnumerable<(WalletTransaction Sale, PlacedOrder Order)> MatchSales(IEnumerable<PlacedOrder> orders, IEnumerable<WalletTransaction> sales)
    {
        var candidates = orders.ToLookup(order => (order.CharacterId, order.TypeId, order.LocationId, order.Price));

        foreach (var sale in sales)
        {
            var order = candidates[(sale.OwnerCharacterId, sale.TypeId, sale.LocationId, sale.UnitPrice)]
                .Where(version => version.Issued <= sale.Date)
                .MaxBy(version => version.Issued);

            if (order is not null)
            {
                yield return (sale, order);
            }
        }
    }

    public static IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> PlacedAt(
        IEnumerable<PlacedOrder> orders, IEnumerable<WalletTransaction> transactions)
    {
        var versions = orders.ToList();

        return PlacedAt(FirstPlaced(versions), Match(versions, transactions));
    }

    /// <summary>
    /// When each order was first placed. A price change re-issues an order, so its current issue time is the
    /// last change, not the listing.
    /// </summary>
    public static IReadOnlyDictionary<(long CharacterId, long OrderId), DateTimeOffset> FirstPlaced(IEnumerable<PlacedOrder> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);

        return orders
            .GroupBy(order => (order.CharacterId, order.OrderId))
            .ToDictionary(group => group.Key, group => group.Min(order => order.Issued));
    }

    /// <summary>
    /// When the order each transaction filled was first placed, so a sale after a scan can be traced to units
    /// listed before it.
    /// </summary>
    public static IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> PlacedAt(
        IReadOnlyDictionary<(long CharacterId, long OrderId), DateTimeOffset> firstPlaced,
        IReadOnlyDictionary<(long Owner, long TransactionId), PlacedOrder> fills)
    {
        ArgumentNullException.ThrowIfNull(firstPlaced);
        ArgumentNullException.ThrowIfNull(fills);

        return fills.ToDictionary(fill => fill.Key, fill => firstPlaced[(fill.Value.CharacterId, fill.Value.OrderId)]);
    }
}
