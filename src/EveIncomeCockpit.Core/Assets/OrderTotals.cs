namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// What open orders add to wealth. Buy-order escrow is secured ISK. Sell orders are pending at their own
/// asking price (gross, before sales tax) and are never revalued with market prices: they become real
/// wealth only when they sell.
/// </summary>
public sealed record OrderTotals(decimal? BuyEscrow, decimal SellPending)
{
    public static OrderTotals Of(IReadOnlyCollection<MarketOrder> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);

        var buys = orders.Where(order => order.IsBuyOrder).ToList();
        decimal? escrow = buys.Exists(order => order.Escrow is null) ? null : buys.Sum(order => order.Escrow!.Value);
        var pending = orders.Where(order => !order.IsBuyOrder).Sum(order => order.Price * order.VolumeRemain);

        return new OrderTotals(escrow, AssetValuation.RoundToCents(pending));
    }
}
