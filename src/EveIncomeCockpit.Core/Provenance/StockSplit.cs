namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// How many units of one item type owned today come from which origin. Own production covers industry output, mined
/// ore and planetary goods beyond every other lot: the colonies' pickups leave no record of their own, and planetary
/// goods bought for the colonies are already a cost of planetary industry, so neither is unexplained (user, 2026-12-11).
/// Units beyond every lot that a character outside trading holds are its own finds (loot, event items, boosters), and
/// event goods beyond every lot are event loot or gifts wherever they are; both count as dropped: only a trading character's stock
/// can be missing a purchase (user, 2026-12-22).
/// </summary>
public sealed record StockSplit(long Opening, long Bought, long Dropped, long Produced, long Unexplained)
{
    public long Quantity => Opening + Bought + Dropped + Produced + Unexplained;

    /// <param name="lots">The lots of this type still owned today, already trimmed to today's quantity.</param>
    /// <param name="owned">The quantity owned today.</param>
    /// <param name="isPlanetary">Whether the type is a planetary resource or commodity.</param>
    /// <param name="mayBeFound">The part of today's quantity that counts as found once no lot explains it.</param>
    public static StockSplit Of(IReadOnlyCollection<Acquisition> lots, long owned, bool isPlanetary, long mayBeFound = 0)
    {
        ArgumentNullException.ThrowIfNull(lots);

        long Of(Func<LotOrigin, bool> origin) => lots.Where(lot => origin(lot.Origin)).Sum(lot => lot.Quantity);

        var beyondLots = Math.Max(0, owned - lots.Sum(lot => lot.Quantity));
        var planetary = isPlanetary ? beyondLots : 0;
        var found = Math.Clamp(mayBeFound, 0, beyondLots - planetary);

        return new StockSplit(
            Of(origin => origin == LotOrigin.OpeningStock),
            Of(origin => origin is LotOrigin.MarketPurchase or LotOrigin.ContractPurchase or LotOrigin.LoyaltyStore),
            Of(origin => origin == LotOrigin.Drop) + found,
            Of(origin => origin is LotOrigin.Industry or LotOrigin.Mining) + planetary,
            beyondLots - planetary - found);
    }
}
