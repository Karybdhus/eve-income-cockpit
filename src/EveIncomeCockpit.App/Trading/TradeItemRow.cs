using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// The sales of one item type in a period. Profit sums only sales with a known basis and linked tax;
/// <see cref="ProfitIsPartial"/> says some sales of the item had none. The average cost is per bought or built unit,
/// null when nothing sold was bought or built (<see cref="NothingAcquired"/>) or when a price paid is unknown.
/// </summary>
public sealed record TradeItemRow(
    string ItemName,
    SaleKind Kind,
    long Quantity,
    decimal Revenue,
    decimal? AverageCost,
    decimal Fees,
    decimal? Profit,
    bool ProfitIsPartial)
{
    public decimal AveragePrice => Quantity > 0 ? Revenue / Quantity : 0m;

    /// <summary>The profit without opening stock units, for the ranking; null if nothing traded had a known profit.</summary>
    public decimal? TradeProfit { get; init; }

    /// <summary>Trade profit as a share of the revenue of the traded units it covers.</summary>
    public decimal? TradeMarginPercent { get; init; }

    /// <summary>Every unit sold came from opening stock, drops or own production: there is no price paid to show.</summary>
    public bool NothingAcquired { get; init; }

    /// <summary>Profit as a share of the revenue of the sales it covers.</summary>
    public decimal? MarginPercent { get; init; }
}
