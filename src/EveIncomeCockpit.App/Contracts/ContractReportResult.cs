namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// The contract page for one period: the listed contracts, newest first, and their totals.
/// </summary>
public sealed record ContractReportResult(IReadOnlyList<ContractListRow> Rows, ContractTotals Totals);
