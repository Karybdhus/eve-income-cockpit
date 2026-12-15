namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// How many units of one item type owned today come from which origin. Own production covers industry output, mined
/// ore and planetary goods beyond every other lot: the colonies' pickups leave no record of their own, and planetary
/// goods bought for the colonies are already a cost of planetary industry, so neither is unexplained (user, 2026-12-11).
/// </summary>
public sealed record StockSplit(long Opening, long Bought, long Dropped, long Produced, long Unexplained)
{
    public long Quantity => Opening + Bought + Dropped + Produced + Unexplained;

    /// <param name="lots">The lots of this type still owned today, already trimmed to today's quantity.</param>
    /// <param name="owned">The quantity owned today.</param>
    /// <param name="isPlanetary">Whether the type is a planetary resource or commodity.</param>
    public static StockSplit Of(IReadOnlyCollection<Acquisition> lots, long owned, bool isPlanetary)
    {
        ArgumentNullException.ThrowIfNull(lots);

        long Of(Func<LotOrigin, bool> origin) => lots.Where(lot => origin(lot.Origin)).Sum(lot => lot.Quantity);

        var beyondLots = Math.Max(0, owned - lots.Sum(lot => lot.Quantity));
        var planetary = isPlanetary ? beyondLots : 0;

        return new StockSplit(
            Of(origin => origin == LotOrigin.OpeningStock),
            Of(origin => origin is LotOrigin.MarketPurchase or LotOrigin.ContractPurchase or LotOrigin.LoyaltyStore),
            Of(origin => origin == LotOrigin.Drop),
            Of(origin => origin is LotOrigin.Industry or LotOrigin.Mining) + planetary,
            beyondLots - planetary);
    }
}
