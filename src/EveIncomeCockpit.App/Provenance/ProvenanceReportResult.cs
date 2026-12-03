namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// What the origin page shows: today's stock by item and origin, drops still to judge, the latest confirmed
/// drops, the best drop sales, and totals. Values are today's prices; a stack without price is never 0.
/// </summary>
public sealed record ProvenanceReportResult(
    IReadOnlyList<StockRow> Stock,
    IReadOnlyList<DropRow> OpenDrops,
    IReadOnlyList<DropRow> ConfirmedDrops,
    IReadOnlyList<DropSaleRow> TopDropSales,
    decimal OpeningValueAtStart,
    decimal OpeningValueToday,
    decimal PurchaseCost,
    decimal PurchaseValueToday,
    decimal ConfirmedDropValue,
    int UnexplainedTypes);
