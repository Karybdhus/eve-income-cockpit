using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.App.Industry;

/// <summary>
/// The industry page of one period. <see cref="UnsoldValue"/> is the Jita value of output still owned: wealth, never
/// profit; null when nothing is owned or nothing has a price. <see cref="UnsoldCost"/> is null while any cost is unknown.
/// </summary>
public sealed record IndustryReportResult(
    IndustryBalance Balance,
    IReadOnlyList<ProductRow> Products,
    IReadOnlyList<IndustryJobRow> Jobs,
    IReadOnlyList<BlueprintRow> Library,
    decimal? UnsoldValue,
    decimal? UnsoldCost);
