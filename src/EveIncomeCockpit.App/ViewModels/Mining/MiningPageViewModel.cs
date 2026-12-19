using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Mining;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.App.ViewModels.Ratting;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Mining;

/// <summary>
/// The mining page: estimated value of what was mined, proven mining income, units and days; the mined value by day;
/// the largest ore types, characters and systems.
/// </summary>
public sealed partial class MiningPageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    public PageLoader Loader { get; } = new();

    private const int ListCount = 10;

    private readonly MiningReport _report;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<ChartColumn> _columns = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CourseTitle))]
    private BucketSize _slotSize;

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _types = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _characters = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _systems = [];

    [ObservableProperty]
    private bool _hasLedger;

    [ObservableProperty]
    private bool _hasData;

    public MiningPageViewModel(MiningReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Load();
    }

    public PeriodSelectorViewModel Period { get; }

    public string CourseTitle => UiText.MiningCourse(SlotSize);

    public bool ShowNothingMined => HasLedger && !HasData;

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

    private void Apply(MiningReportResult result)
    {
        HasLedger = result.HasLedger;
        HasData = result.Summary.Days.Count > 0;
        Tiles = TilesOf(result).Select(tile => tile.ExplainedBy(UiText.NotFetchedReason(DataModule.Mining))).ToList();
        SlotSize = result.Course?.Size ?? BucketSize.Day;
        Columns = (result.Course?.Columns ?? []).Select(column => new ChartColumn(column.Start.ToDateTime(TimeOnly.MinValue), column.Value)).ToList();
        Types = Rows(result.ByType, withValue: true);
        Characters = Rows(result.ByCharacter, withValue: true);
        Systems = Rows(result.BySystem, withValue: false);
        OnPropertyChanged(nameof(ShowNothingMined));
    }

    private static List<HighlightRowViewModel> Rows(IReadOnlyList<MinedRow> rows, bool withValue)
    {
        return rows.Take(ListCount)
            .Select(row => new HighlightRowViewModel(
                UiText.Quantity(row.Units), row.Name, withValue ? (row.Value is { } value ? UiText.ShortIsk(value) : UiText.NotFetched) : ""))
            .ToList();
    }

    // Before any mining ledger was read every figure is unknown; afterwards a period without mining or sales is 0.
    private List<KpiTileViewModel> TilesOf(MiningReportResult result)
    {
        var summary = result.Summary;
        string Known(string value) => HasLedger ? value : UiText.NotFetched;

        return
        [
            new(UiText.MinedValue, Known(UiText.Isk(summary.EstimatedValue)), UiText.MinedValueNote, HasData ? UiText.MinedValueDetail(result.RawEstimatedValue, summary.UnitsWithoutPrice) : ""),
            new(UiText.MiningIncome, Known(UiText.Isk(result.ProvenIncome ?? 0m)), UiText.MiningIncomeNote),
            new(UiText.MinedUnits, Known(UiText.Quantity(summary.Units)), UiText.MinedUnitsNote),
            new(UiText.MiningDays, Known(UiText.Quantity(summary.Days.Count)), UiText.MiningDaysNote, HasData ? UiText.MiningCharactersDetail(summary.CharacterCount) : ""),
        ];
    }
}
