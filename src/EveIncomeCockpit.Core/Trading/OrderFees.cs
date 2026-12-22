namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Names every broker fee by the order version issued in its second: a new order when <see cref="ListingFees"/> took the
/// fee for its listing, else a price change. Orders issued in one second share its fee by order value.
/// </summary>
internal static class OrderFees
{
    public static IReadOnlyList<OrderFee> Of(
        IReadOnlyDictionary<(long CharacterId, DateTimeOffset At), decimal> fees,
        IEnumerable<PlacedOrder> versions,
        IEnumerable<(PlacedOrder Order, decimal Fee)> listings,
        IEnumerable<(PlacedOrder Listing, decimal Amount)> shares)
    {
        var issued = versions.Where(version => version.Price * version.VolumeTotal > 0m).ToLookup(version => (version.CharacterId, version.Issued));
        var listed = listings.Select(listing => listing.Order).ToHashSet();
        var traded = shares.GroupBy(share => share.Listing).ToDictionary(group => group.Key, group => group.Sum(share => share.Amount));

        return fees.SelectMany(fee => Split(fee.Key, fee.Value, issued[fee.Key].ToList(), listed, traded)).ToList();
    }

    private static IEnumerable<OrderFee> Split(
        (long CharacterId, DateTimeOffset At) key, decimal fee, List<PlacedOrder> orders, HashSet<PlacedOrder> listed, Dictionary<PlacedOrder, decimal> traded)
    {
        if (orders.Count == 0)
        {
            yield return new OrderFee(key.CharacterId, key.At, OrderFeeKind.Unknown, null, fee, 0m);
            yield break;
        }

        var value = orders.Sum(order => order.Price * order.VolumeTotal);
        var left = fee;

        // The last order takes the rest, so the parts always add up to the fee paid.
        foreach (var (index, order) in orders.Index())
        {
            var paid = index == orders.Count - 1 ? left : Math.Round(fee * order.Price * order.VolumeTotal / value, 2);
            left -= paid;

            yield return new OrderFee(key.CharacterId, key.At, KindOf(order, listed), order, paid, traded.GetValueOrDefault(order));
        }
    }

    private static OrderFeeKind KindOf(PlacedOrder order, HashSet<PlacedOrder> listed)
    {
        return !listed.Contains(order) ? OrderFeeKind.PriceChange : order.IsBuy ? OrderFeeKind.NewBuyOrder : OrderFeeKind.NewSellOrder;
    }
}
