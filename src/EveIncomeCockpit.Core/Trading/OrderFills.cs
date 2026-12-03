using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Finds the order each market transaction filled: character, item, location, side and exact price match a
/// version of the order issued before the transaction (the latest such version). The result says when that
/// order was first placed, so a sale after a scan can be traced to units listed before it.
/// </summary>
public static class OrderFills
{
    public static IReadOnlyDictionary<(long Owner, long TransactionId), DateTimeOffset> PlacedAt(
        IEnumerable<PlacedOrder> orders, IEnumerable<WalletTransaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(transactions);

        var versions = orders.ToList();
        var candidates = versions.ToLookup(order => (order.CharacterId, order.TypeId, order.LocationId, order.IsBuy, order.Price));
        var firstPlaced = versions
            .GroupBy(order => (order.CharacterId, order.OrderId))
            .ToDictionary(group => group.Key, group => group.Min(order => order.Issued));
        var placed = new Dictionary<(long, long), DateTimeOffset>();

        foreach (var row in transactions)
        {
            var order = candidates[(row.OwnerCharacterId, row.TypeId, row.LocationId, row.IsBuy, row.UnitPrice)]
                .Where(version => version.Issued <= row.Date)
                .MaxBy(version => version.Issued);

            if (order is not null)
            {
                placed[(row.OwnerCharacterId, row.TransactionId)] = firstPlaced[(order.CharacterId, order.OrderId)];
            }
        }

        return placed;
    }
}
