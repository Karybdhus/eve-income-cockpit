using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.Assets;

/// <summary>
/// Everything the wealth page needs for one period and one choice of characters.
/// </summary>
public sealed record WealthReportResult(
    DateTimeOffset From,
    DateTimeOffset Until,
    WealthChange Change,
    WealthChangeByKind? ChangeByKind,
    WealthTotal Current,
    PendingWealth Pending,
    HistoryResolution Resolution,
    IReadOnlyList<WealthPoint> History,
    IReadOnlyList<AssetListRow> Assets);
