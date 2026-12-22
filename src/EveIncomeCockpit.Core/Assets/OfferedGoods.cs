namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Goods up for sale in sell orders and contracts, valued like the same goods in a hangar: cancelling the listing
/// gives exactly this value back. Blueprints and goods without a price therefore add nothing, as in secured wealth.
/// </summary>
public static class OfferedGoods
{
    public static decimal MarketValue(IEnumerable<(int TypeId, long Quantity)> goods, PriceBook prices, Func<int, ItemType?> typeOf)
    {
        ArgumentNullException.ThrowIfNull(goods);
        ArgumentNullException.ThrowIfNull(prices);
        ArgumentNullException.ThrowIfNull(typeOf);

        var exact = goods
            .Where(stack => !AssetValuation.IsBlueprint(typeOf(stack.TypeId)))
            .Sum(stack => stack.Quantity * (prices.Find(stack.TypeId)?.Price ?? 0m));

        return AssetValuation.RoundToCents(exact);
    }
}
