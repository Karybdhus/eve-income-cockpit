using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// The units of one item type sold in a period from one origin. Cost and profit sum only sales with a known basis and linked tax;
/// <see cref="ProfitIsPartial"/> says some sales of the item had none. The cost is what the sold units cost, null when
/// no sale has a known basis; it is 0 for units nobody paid for (<see cref="NothingAcquired"/>).
/// </summary>
public sealed record TradeItemRow(
    string ItemName,
    SaleKind Kind,
    long Quantity,
    decimal Revenue,
    decimal? Cost,
    decimal Fees,
    decimal? Profit,
    bool ProfitIsPartial)
{
    /// <summary>The profit without opening stock units, for the ranking; null if nothing traded had a known profit.</summary>
    public decimal? TradeProfit { get; init; }

    /// <summary>Trade profit as a share of what the traded units cost (markup); null without a price paid.</summary>
    public decimal? TradeMarkupPercent { get; init; }

    /// <summary>Every unit sold came from opening stock, drops or own production: there is no price paid to show.</summary>
    public bool NothingAcquired { get; init; }

    /// <summary>The goods kind of the item (hacking, salvage, ...), which names where units without a receipt came from.</summary>
    public IncomeCategory? GoodsKind { get; init; }

    /// <summary>
    /// Profit of the paid units (bought, built, LP store) as a share of what they cost: the markup. Found goods and
    /// opening stock have no cost to mark up, so an item sold only from them has none.
    /// </summary>
    public decimal? MarkupPercent { get; init; }
}
