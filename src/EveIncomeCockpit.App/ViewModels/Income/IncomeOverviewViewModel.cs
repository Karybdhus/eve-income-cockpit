using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Overview;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// The overview: summary tiles, one pie for the whole period with its legend, every area beside the previous period,
/// what needs attention and the latest income entries.
/// </summary>
public sealed partial class IncomeOverviewViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    public PageLoader Loader { get; } = new();

    private const int RecentCount = 10;

    private readonly OverviewReport _report;
    private readonly Action<HintTarget> _openPage;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<PieSlice> _slices = [];

    [ObservableProperty]
    private IReadOnlyList<LegendRowViewModel> _legend = [];

    [ObservableProperty]
    private IReadOnlyList<ComparisonRowViewModel> _areas = [];

    [ObservableProperty]
    private IReadOnlyList<OverviewHint> _hints = [];

    [ObservableProperty]
    private string _total = "";

    [ObservableProperty]
    private string _status = "";

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private bool _hasRecent;

    [ObservableProperty]
    private bool _hasPrevious;

    [ObservableProperty]
    private bool _hasLiquidation;

    public IncomeOverviewViewModel(OverviewReport report, ColumnLayoutStore layout, Action<HintTarget>? openPage = null)
    {
        _report = report;
        _openPage = openPage ?? (_ => { });
        Recent = new PaymentTableViewModel("overview.recent", showSource: false, paged: false, layout);
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Refresh();
    }

    public PeriodSelectorViewModel Period { get; }

    public PaymentTableViewModel Recent { get; }

    public bool HasNoHints => Hints.Count == 0;

    [RelayCommand]
    private void OpenHint(OverviewHint hint)
    {
        ArgumentNullException.ThrowIfNull(hint);

        _openPage(hint.Target);
    }

    /// <summary>Called when the page is shown, e.g. after a sync: new months may have appeared.</summary>
    public void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        Load();
    }

    private void Load()
    {
        var period = Period.Current();
        Loader.Run(() => _report.Load(period), Apply);
    }

    private void Apply(OverviewResult result)
    {
        var income = result.Income;

        HasData = result.HasIncome;
        HasPrevious = result.HasPrevious;
        Total = IsSynced(result) ? UiText.Isk(income.Summary.KnownTotal) : UiText.NotFetched;
        Status = UiText.DataStatus(income.CharacterCount, income.LastCompleteSync);
        Tiles = SummaryTiles(result);
        Slices = IncomeBreakdown.Slices(income.Summary);
        Legend = IncomeBreakdown.Legend(income.Summary);
        HasLiquidation = income.Summary.Liquidation is { } sold && sold != 0m;
        Areas = result.Categories.Select(row => ComparisonRowViewModel.Of(row, HasPrevious)).ToList();
        Hints = result.Hints;
        Recent.SetRows(income.Entries
            .Select(entry => new PaymentRowViewModel(entry))
            .Where(row => row.Category is not null)
            .Take(RecentCount)
            .ToList());
        HasRecent = Recent.TotalCount > 0;
        OnPropertyChanged(nameof(HasNoHints));
    }

    // A period the synced journal covers earned 0 when nothing happened; only before the stored journal is income unknown.
    private static bool IsSynced(OverviewResult result)
    {
        return result.Income.Summary.Known.Count > 0;
    }

    // No snapshot means no wealth figure.
    private static List<KpiTileViewModel> SummaryTiles(OverviewResult result)
    {
        var income = result.Income;
        var known = IsSynced(result);
        var wealth = result.Wealth.Secured is { } secured ? UiText.Isk(secured) : UiText.NotFetched;

        return
        [
            new KpiTileViewModel(UiText.IncomeTotal, known ? UiText.Isk(income.Summary.KnownTotal) : UiText.NotFetched, UiText.IncomeTotalNote,
                result.HasPrevious ? UiText.PreviousPeriod(result.Previous!.Summary.KnownTotal) : "").ExplainedBy(UiText.NotFetchedReason(DataModule.Income)),
            new KpiTileViewModel(UiText.SecuredWealth, wealth, UiText.SecuredWealthNote, WealthDetail(result)).ExplainedBy(UiText.NotFetchedReason(DataModule.Assets)),
            new KpiTileViewModel(UiText.WalletBalance, income.WalletBalance is { } balance ? UiText.Isk(balance) : UiText.NotFetched, UiText.WalletBalanceNote)
                .ExplainedBy(UiText.NotFetchedReason(DataModule.Income)),
            new KpiTileViewModel(UiText.Unassigned, known ? UiText.Isk(income.Summary.Unassigned) : UiText.NotFetched, UiText.UnassignedNote)
                .ExplainedBy(UiText.NotFetchedReason(DataModule.Income)),
        ];
    }

    // A character with missing parts makes the total unknown; the measured part is still worth showing, labelled as partial.
    private static string WealthDetail(OverviewResult result)
    {
        return result.Wealth.Secured is null
            ? UiText.PartialWealthDetail(result.Wealth.KnownSecured, result.Wealth.IncompleteCharacters.Count)
            : UiText.WealthChangeDetail(result.WealthChange.Amount, result.WealthChange.FromFirstMeasurement);
    }
}
