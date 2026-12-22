using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// One market sale of the period, for the list by time. Revenue plus fees minus cost is the profit; cost and profit are
/// null while the sale's basis or tax is unknown.
/// </summary>
public sealed record TradeSaleRow(
    DateTimeOffset At,
    string CharacterName,
    string ItemName,
    SaleKind Kind,
    long Quantity,
    decimal? Cost,
    decimal Revenue,
    decimal Fees,
    decimal? Profit)
{
    /// <summary>The chart column the sale belongs to.</summary>
    public DateTime SlotStart { get; init; }

    /// <summary>Every unit sold came from opening stock, drops or own production: there is no price paid to show.</summary>
    public bool NothingAcquired { get; init; }

    /// <summary>The goods kind of the item (hacking, salvage, ...), which names where units without a receipt came from.</summary>
    public IncomeCategory? GoodsKind { get; init; }
}
