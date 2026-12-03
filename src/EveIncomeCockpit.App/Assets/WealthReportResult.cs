using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.Assets;

/// <summary>
/// Everything the wealth page needs for one period and one choice of characters.
/// </summary>
public sealed record WealthReportResult(
    DateTimeOffset From,
    DateTimeOffset Until,
    WealthChange Change,
    WealthTotal Current,
    HistoryResolution Resolution,
    IReadOnlyList<WealthPoint> History,
    IReadOnlyList<AssetListRow> Assets)
{
    /// <summary>Price of the open sales and buybacks of the chosen characters; null while their contracts were never read.</summary>
    public decimal? ContractPending { get; init; }
}
