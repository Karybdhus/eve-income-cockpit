using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// What the trading page shows for one period: sales by item, the period balance, tied capital, the daily
/// course, the cost of the goods sold (for the turnover) and the single sales.
/// </summary>
public sealed record TradingReportResult(
    IReadOnlyList<TradeItemRow> Items,
    TradingBalance Balance,
    TradingCapital Capital,
    IReadOnlyList<TradeDay> Days,
    decimal CostOfGoodsSold)
{
    /// <summary>Every sale of the period, newest first.</summary>
    public IReadOnlyList<TradeSaleRow> Sales { get; init; } = [];
}
