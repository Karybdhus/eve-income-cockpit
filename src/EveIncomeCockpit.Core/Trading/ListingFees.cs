using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Splits the broker fees (with the SCC surcharge of the same second) into the listing fees of orders, which
/// belong to the units the order traded, and the running fees of the period. ESI books a fee without an order
/// reference, so only a fee in the very second an order version was issued can be tied to it; and the order
/// history only knows the last issue of an order, which after a price change is the change, not the listing.
/// A change costs a fraction of a full listing fee, so <see cref="ListingRate"/> decides by the rate. Each filled unit
/// carries its share of the listing fee; the shares of units never traded stay running fees, on the day paid.
/// </summary>
public static class ListingFees
{
    private static readonly HashSet<string> FeeRefTypes = ["brokers_fee", "market_provider_tax"];

    public static ListingFeeSplit Split(
        IEnumerable<JournalEntry> journal,
        IEnumerable<PlacedOrder> orders,
        IReadOnlyDictionary<(long Owner, long TransactionId), PlacedOrder> fills,
        IEnumerable<WalletTransaction> transactions,
        Func<PlacedOrder, decimal?>? expectedRate = null)
    {
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(fills);
        ArgumentNullException.ThrowIfNull(transactions);

        var versions = orders.ToList();
        var fees = FeesBySecond(journal);
        var listings = Listings(fees, BrokerFeesBySecond(journal), versions, expectedRate ?? (_ => null));
        var shares = SharesByTransaction(listings, fills, transactions);
        var assigned = shares.Values
            .GroupBy(share => (share.Listing.CharacterId, share.Listing.Issued))
            .ToDictionary(group => group.Key, group => group.Sum(share => share.Amount));

        var running = fees
            .Select(fee => new BrokerFee(fee.Key.At, fee.Value - assigned.GetValueOrDefault(fee.Key)))
            .Where(fee => fee.Amount != 0m)
            .ToList();

        return new ListingFeeSplit(shares.ToDictionary(share => share.Key, share => share.Value.Amount), running)
        {
            Fees = OrderFees.Of(fees, versions, listings, shares.Values),
        };
    }

    // Broker fee and SCC surcharge of one order version are booked in the same second.
    private static Dictionary<(long CharacterId, DateTimeOffset At), decimal> FeesBySecond(IEnumerable<JournalEntry> journal)
    {
        return journal
            .Where(entry => FeeRefTypes.Contains(entry.RefType) && entry.Amount is < 0m)
            .GroupBy(entry => (entry.OwnerCharacterId, entry.Date))
            .ToDictionary(group => group.Key, group => group.Sum(entry => entry.Amount!.Value));
    }

    // The broker fee alone, without the SCC surcharge, is what the broker fee formula predicts.
    private static Dictionary<(long CharacterId, DateTimeOffset At), decimal> BrokerFeesBySecond(IEnumerable<JournalEntry> journal)
    {
        return journal
            .Where(entry => entry.RefType == "brokers_fee" && entry.Amount is < 0m)
            .GroupBy(entry => (entry.OwnerCharacterId, entry.Date))
            .ToDictionary(group => group.Key, group => -group.Sum(entry => entry.Amount!.Value));
    }

    // Orders placed together (multi-sell) share one fee per second; it is split by order value.
    private static List<(PlacedOrder Order, decimal Fee)> Listings(
        Dictionary<(long CharacterId, DateTimeOffset At), decimal> fees,
        Dictionary<(long CharacterId, DateTimeOffset At), decimal> brokerFees,
        IEnumerable<PlacedOrder> orders,
        Func<PlacedOrder, decimal?> expectedRate)
    {
        var placedTogether = orders
            .GroupBy(order => (order.CharacterId, order.OrderId))
            .Select(group => group.MinBy(order => order.Issued)!)
            .Where(order => order.Price * order.VolumeTotal > 0m && fees.ContainsKey((order.CharacterId, order.Issued)))
            .GroupBy(order => (order.CharacterId, order.Issued))
            .ToList();

        var candidates = placedTogether
            .SelectMany(group =>
            {
                var fee = fees[group.Key];
                var value = group.Sum(order => order.Price * order.VolumeTotal);
                var verdict = ByFormula(group.ToList(), brokerFees.GetValueOrDefault(group.Key), expectedRate);

                return group.Select(order => (Order: order, Fee: fee * order.Price * order.VolumeTotal / value, Rate: -fee / value, Verdict: verdict));
            })
            .ToList();

        var referenceRate = candidates
            .GroupBy(candidate => (candidate.Order.CharacterId, candidate.Order.LocationId, candidate.Order.IsBuy))
            .ToDictionary(group => group.Key, group => ListingRate.Reference(group.Select(candidate => candidate.Rate).ToList()));

        return candidates
            .Where(candidate => candidate.Verdict ?? ListingRate.IsListing(candidate.Rate, referenceRate[(candidate.Order.CharacterId, candidate.Order.LocationId, candidate.Order.IsBuy)]))
            .Select(candidate => (candidate.Order, candidate.Fee))
            .ToList();
    }

    // Null when a rate is unknown (player structure, no fee basis) or the fee lies above today's formula,
    // which happens for orders placed before skills or standings rose; the observed rate decides those.
    private static bool? ByFormula(List<PlacedOrder> placedTogether, decimal brokerFee, Func<PlacedOrder, decimal?> expectedRate)
    {
        var rates = placedTogether.Select(expectedRate).ToList();

        if (rates.Exists(rate => rate is null))
        {
            return null;
        }

        var expected = placedTogether.Zip(rates, (order, rate) => MarketFees.Listing(rate!.Value, order.Price * order.VolumeTotal)).Sum();

        return ListingRate.ByFormula(brokerFee, expected);
    }

    // Units are taken in time order; a fill beyond the listed volume (an unclear match) gets no share.
    private static Dictionary<(long Owner, long TransactionId), (PlacedOrder Listing, decimal Amount)> SharesByTransaction(
        List<(PlacedOrder Order, decimal Fee)> listings,
        IReadOnlyDictionary<(long Owner, long TransactionId), PlacedOrder> fills,
        IEnumerable<WalletTransaction> transactions)
    {
        var listingByOrder = listings.ToDictionary(listing => (listing.Order.CharacterId, listing.Order.OrderId));
        var unitsLeft = listings.ToDictionary(listing => (listing.Order.CharacterId, listing.Order.OrderId), listing => listing.Order.VolumeTotal);
        var shares = new Dictionary<(long, long), (PlacedOrder, decimal)>();

        foreach (var row in transactions.OrderBy(row => row.Date).ThenBy(row => row.TransactionId))
        {
            if (!fills.TryGetValue((row.OwnerCharacterId, row.TransactionId), out var filled)
                || !listingByOrder.TryGetValue((filled.CharacterId, filled.OrderId), out var listing))
            {
                continue;
            }

            var order = (listing.Order.CharacterId, listing.Order.OrderId);
            var units = Math.Min(row.Quantity, unitsLeft[order]);
            unitsLeft[order] -= units;

            if (units > 0)
            {
                shares[(row.OwnerCharacterId, row.TransactionId)] = (listing.Order, Math.Round(listing.Fee * units / listing.Order.VolumeTotal, 2));
            }
        }

        return shares;
    }
}
