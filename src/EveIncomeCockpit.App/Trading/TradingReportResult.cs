using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// What the trading page shows for one period: sales by item, the period balance, tied capital, the course in
/// columns of <see cref="SlotSize"/>, the cost of the goods sold (for the turnover) and the single sales.
/// </summary>
public sealed record TradingReportResult(
    IReadOnlyList<TradeItemRow> Items,
    TradingBalance Balance,
    TradingCapital Capital,
    IReadOnlyList<TradeSlot> Slots,
    decimal CostOfGoodsSold)
{
    public BucketSize SlotSize { get; init; } = BucketSize.Day;

    /// <summary>Every sale of the period, newest first.</summary>
    public IReadOnlyList<TradeSaleRow> Sales { get; init; } = [];
}
