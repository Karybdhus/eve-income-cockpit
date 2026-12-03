namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// The capital trading ties up today: ISK in buy-order escrow and bought goods still owned (in hangars and sell
/// orders) at their purchase cost. Opening stock is old wealth and not trading capital.
/// </summary>
public sealed record TradingCapital(decimal? BuyEscrow, decimal GoodsAtCost)
{
    public decimal? Total => BuyEscrow + GoodsAtCost;
}
