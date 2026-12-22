using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Sell orders that are no longer open, with the units they still held when they were cancelled or expired: those
/// went back to the hangar. A price change keeps the order and its total, so the remainder is the total less every
/// unit any version of the order sold.
/// </summary>
public static class ClosedListings
{
    public static IReadOnlyList<ClosedListing> Of(
        IEnumerable<PlacedOrder> versions,
        IEnumerable<WalletTransaction> transactions,
        IReadOnlyDictionary<(long Owner, long TransactionId), PlacedOrder> fills,
        IReadOnlySet<(long CharacterId, long OrderId)> openOrders)
    {
        ArgumentNullException.ThrowIfNull(versions);
        ArgumentNullException.ThrowIfNull(transactions);
        ArgumentNullException.ThrowIfNull(fills);
        ArgumentNullException.ThrowIfNull(openOrders);

        var sold = transactions
            .Where(row => fills.ContainsKey((row.OwnerCharacterId, row.TransactionId)))
            .GroupBy(row => (fills[(row.OwnerCharacterId, row.TransactionId)].CharacterId, fills[(row.OwnerCharacterId, row.TransactionId)].OrderId))
            .ToDictionary(group => group.Key, group => group.Sum(row => (long)row.Quantity));

        return versions
            .Where(version => !version.IsBuy)
            .GroupBy(version => (version.CharacterId, version.OrderId))
            .Where(order => !openOrders.Contains(order.Key))
            .Select(order => new ClosedListing(
                order.Key.CharacterId,
                order.First().TypeId,
                order.Min(version => version.Issued),
                order.Max(version => version.Issued),
                Math.Max(0, order.Max(version => version.VolumeTotal) - sold.GetValueOrDefault(order.Key))))
            .Where(listing => listing.Unsold > 0)
            .ToList();
    }
}
