using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Corporation;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.App.ViewModels.Ratting;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Corporation;

/// <summary>
/// The corporation page: balance of all divisions, incoming, outgoing and net money of the period; the net by day; the
/// divisions; the money by entry type and the latest entries. A choice appears when several corporations are readable.
/// </summary>
public sealed partial class CorporationPageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{

    public string CourseTitle => UiText.CorporationCourse(SlotSize);
    public PageLoader Loader { get; } = new();

    private const int ListCount = 10;

    private readonly CorporationReport _report;
    private bool _loading;

    [ObservableProperty]
    private IReadOnlyList<CorporationChoice> _corporations = [];

    [ObservableProperty]
    private CorporationChoice? _selectedCorporation;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<ChartColumn> _columns = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CourseTitle))]
    private BucketSize _slotSize = BucketSize.Day;

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _divisions = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _byType = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _latest = [];

    [ObservableProperty]
    private string _grantedBy = "";

    [ObservableProperty]
    private bool _hasCorporation;

    [ObservableProperty]
    private bool _hasEntries;

    public CorporationPageViewModel(CorporationReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Load();
    }

    public PeriodSelectorViewModel Period { get; }

    public bool HasChoice => Corporations.Count > 1;

    public void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        Load();
    }

    partial void OnSelectedCorporationChanged(CorporationChoice? value)
    {
        if (!_loading)
        {
            Load();
        }
    }

    private void Load()
    {
        var period = Period.Current();
        var corporationId = SelectedCorporation?.CorporationId;
        Loader.Run(() => _report.Load(period, corporationId), Apply);
    }

    private void Apply(CorporationReportResult result)
    {
        _loading = true;
        Corporations = result.Corporations;
        SelectedCorporation = result.Selected;
        _loading = false;

        HasCorporation = result.Selected is not null;
        HasEntries = result.Summary.Incoming is not null;
        GrantedBy = result.Selected is { } selected ? UiText.CorporationGrantedBy(selected.GrantedBy) : "";
        Tiles = TilesOf(result);
        Columns = result.Summary.Slots.Select(slot => new ChartColumn(slot.Start, slot.Net)).ToList();
        SlotSize = result.Summary.SlotSize;
        Divisions = result.Divisions
            .Select(division => new HighlightRowViewModel("", UiText.DivisionName(division.Division, division.Name), division.Balance is { } balance ? UiText.ShortIsk(balance) : UiText.NotFetched))
            .ToList();
        ByType = result.Summary.ByRefType.Take(ListCount)
            .Select(row => new HighlightRowViewModel(UiText.Quantity(row.Count), UiText.RefTypeName(row.RefType, row.Amount), UiText.ShortIsk(row.Amount)))
            .ToList();
        Latest = result.Latest
            .Select(entry => new HighlightRowViewModel(UiText.Date(entry.Date), UiText.RefTypeName(entry.RefType, entry.Amount), entry.Amount is { } amount ? UiText.ShortIsk(amount) : UiText.NotFetched))
            .ToList();
        OnPropertyChanged(nameof(HasChoice));
    }

    // A read corporation journal without entries in the period moved 0; before the first read it is unknown. The
    // balance is today's state.
    private static List<KpiTileViewModel> TilesOf(CorporationReportResult result)
    {
        var summary = result.Summary;
        var isRead = result.Divisions.Count > 0;
        string Amount(decimal? value) => value is { } known ? UiText.Isk(known) : isRead ? UiText.Isk(0m) : UiText.NotFetched;

        return
        [
            new(UiText.CorporationBalance, Amount(result.TotalBalance), UiText.CorporationBalanceNote),
            new(UiText.CorporationIncoming, Amount(summary.Incoming), UiText.CorporationIncomingNote, UiText.InternalTransfers(summary.Internal)),
            new(UiText.CorporationOutgoing, Amount(summary.Outgoing), UiText.CorporationOutgoingNote),
            new(UiText.CorporationNet, Amount(summary.Net), UiText.CorporationNetNote),
        ];
    }
}
