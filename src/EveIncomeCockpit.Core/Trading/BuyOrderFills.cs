using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Finds the buy order each purchase filled. A buy order reaches beyond its station: the goods arrive where the seller
/// is, so the location of a purchase says little about its order. What counts is character, item, the price the order had at
/// that moment and units still open. Of several orders that fit, one with room for the whole purchase wins, then the
/// one at the same station, then the older one. Readings of the units left rule out orders that did not trade by then. A purchase no order fits stays without one instead of being guessed.
/// </summary>
internal static class BuyOrderFills
{
    public static IEnumerable<(WalletTransaction Purchase, PlacedOrder Order)> Match(
        IEnumerable<PlacedOrder> orders, IEnumerable<WalletTransaction> purchases, IEnumerable<OrderReading> readings)
    {
        var readingsOf = readings.ToLookup(reading => (reading.CharacterId, reading.OrderId));
        var openOrders = orders
            .GroupBy(order => (order.CharacterId, order.OrderId))
            .Select(versions => new OpenOrder(versions.OrderBy(version => version.Issued).ToList(), new OrderProgress(readingsOf[versions.Key].ToList())))
            .ToLookup(order => (order.First.CharacterId, order.First.TypeId));

        foreach (var purchase in purchases.OrderBy(row => row.Date).ThenBy(row => row.TransactionId))
        {
            var match = openOrders[(purchase.OwnerCharacterId, purchase.TypeId)]
                .Select(order => (Order: order, Version: order.VersionAt(purchase.Date), Room: order.RoomFor(purchase)))
                .Where(candidate => candidate.Room > 0 && candidate.Version?.Price == purchase.UnitPrice)
                .OrderByDescending(candidate => candidate.Room >= purchase.Quantity)
                .ThenByDescending(candidate => candidate.Version!.LocationId == purchase.LocationId)
                .ThenBy(candidate => candidate.Order.First.Issued)
                .FirstOrDefault();

            if (match.Version is { } version)
            {
                match.Order.UnitsTraded += purchase.Quantity;

                yield return (purchase, version);
            }
        }
    }

    private sealed class OpenOrder(List<PlacedOrder> versions, OrderProgress progress)
    {
        public PlacedOrder First => versions[0];

        public long UnitsTraded { get; set; }

        /// <summary>Units the order can still have traded when the purchase happened; 0 if it cannot have filled it.</summary>
        public long RoomFor(WalletTransaction purchase)
        {
            return progress.WasClosedBefore(purchase.Date) || !progress.Reaches(First.LocationId, purchase.LocationId)
                ? 0
                : progress.MostTradedBy(purchase.Date, First.VolumeTotal) - UnitsTraded;
        }

        public PlacedOrder? VersionAt(DateTimeOffset at)
        {
            return versions.FindLast(version => version.Issued <= at);
        }
    }
}
