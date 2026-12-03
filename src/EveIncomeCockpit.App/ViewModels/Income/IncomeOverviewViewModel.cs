using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// The overview: summary tiles, one pie for the whole period with its legend and the latest income entries.
/// </summary>
public sealed partial class IncomeOverviewViewModel : ViewModelBase, IRefreshOnShow
{
    private const int RecentCount = 10;

    private readonly IncomeReport _report;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<PieSlice> _slices = [];

    [ObservableProperty]
    private IReadOnlyList<LegendRowViewModel> _legend = [];

    [ObservableProperty]
    private string _total = "";

    [ObservableProperty]
    private string _status = "";

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private bool _hasRecent;

    public IncomeOverviewViewModel(IncomeReport report, ColumnLayoutStore layout)
    {
        _report = report;
        Recent = new PaymentTableViewModel("overview.recent", showSource: false, paged: false, layout);
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Refresh();
    }

    public PeriodSelectorViewModel Period { get; }

    public PaymentTableViewModel Recent { get; }

    /// <summary>Called when the page is shown, e.g. after a sync: new months may have appeared.</summary>
    public void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        Load();
    }

    private void Load()
    {
        var result = _report.Load(Period.Current());

        HasData = result.Entries.Count > 0;
        Total = HasData ? UiText.Isk(result.Summary.KnownTotal) : UiText.Unknown;
        Status = UiText.DataStatus(result.CharacterCount, result.LastCompleteSync);
        Tiles = SummaryTiles(result);
        Slices = IncomeBreakdown.Slices(result.Summary);
        Legend = IncomeBreakdown.Legend(result.Summary);
        Recent.SetRows(result.Entries
            .Select(entry => new PaymentRowViewModel(entry))
            .Where(row => row.Category is not null)
            .Take(RecentCount)
            .ToList());
        HasRecent = Recent.TotalCount > 0;
    }

    private static List<KpiTileViewModel> SummaryTiles(IncomeReportResult result)
    {
        var known = result.Entries.Count > 0;

        return
        [
            new(UiText.IncomeTotal, known ? UiText.Isk(result.Summary.KnownTotal) : UiText.Unknown, UiText.IncomeTotalNote,
                UiText.FromOpeningStock(result.ProfitFromOpeningStock)),
            new(UiText.WalletBalance, result.WalletBalance is { } balance ? UiText.Isk(balance) : UiText.Unknown, UiText.WalletBalanceNote),
            new(UiText.FeesAndTaxes, known ? UiText.Isk(result.FeesAndTaxes) : UiText.Unknown, UiText.FeesAndTaxesNote),
            new(UiText.Unassigned, known ? UiText.Isk(result.Summary.Unassigned) : UiText.Unknown, UiText.UnassignedNote),
        ];
    }
}
