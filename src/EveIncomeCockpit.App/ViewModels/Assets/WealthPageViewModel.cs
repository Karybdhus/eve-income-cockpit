using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Assets;
using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.ViewModels.Assets;

/// <summary>
/// The wealth page: summary tiles, the composition at the end of the period as a pie, the history inside
/// the period, and the asset list filtered to prime pieces unless the user asks for all items. The ticked
/// characters count as one whole in everything on the page; unticking one removes it everywhere.
/// </summary>
public sealed partial class WealthPageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    public PageLoader Loader { get; } = new();

    private const string UnknownPlaceKey = "unknown";

    private readonly WealthReport _report;
    private readonly UserPreferences _preferences;
    private IReadOnlyList<AssetListRow> _assets = [];

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<PieSlice> _slices = [];

    [ObservableProperty]
    private IReadOnlyList<LegendRowViewModel> _legend = [];

    [ObservableProperty]
    private IReadOnlyList<WealthPoint> _history = [];

    [ObservableProperty]
    private DateTimeOffset? _historyFrom;

    [ObservableProperty]
    private DateTimeOffset? _historyUntil;

    [ObservableProperty]
    private string _historyRange = "";

    [ObservableProperty]
    private IReadOnlyList<WealthChangeRowViewModel> _changes = [];

    [ObservableProperty]
    private string _changeTotal = "";

    [ObservableProperty]
    private bool _historyShowsTimes = true;

    [ObservableProperty]
    private IReadOnlyList<CharacterToggleViewModel> _characters = [];

    [ObservableProperty]
    private string _total = "";

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private string _countText = "";

    [ObservableProperty]
    private IReadOnlyList<FilterOptionViewModel> _placeOptions = [];

    [ObservableProperty]
    private FilterOptionViewModel? _selectedPlace;

    [ObservableProperty]
    private bool _showAllItems;

    public WealthPageViewModel(WealthReport report, UserPreferences preferences, ColumnLayoutStore layout)
    {
        _report = report;
        _preferences = preferences;
        Table = new AssetTableViewModel(layout);
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Refresh();
    }

    public PeriodSelectorViewModel Period { get; }

    public AssetTableViewModel Table { get; }

    /// <summary>After a sync new characters may exist; earlier ticks are kept.</summary>
    public void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        RebuildCharacters();
        Load();
    }

    partial void OnSelectedPlaceChanged(FilterOptionViewModel? value)
    {
        ApplyFilter();
    }

    partial void OnShowAllItemsChanged(bool value)
    {
        ApplyFilter();
    }

    private void RebuildCharacters()
    {
        var unticked = Characters.Where(toggle => !toggle.IsSelected).Select(toggle => toggle.CharacterId).ToHashSet(StringComparer.Ordinal);

        Characters = _report.CharacterNames()
            .OrderBy(pair => pair.Value, StringComparer.CurrentCulture)
            .Select(pair => new CharacterToggleViewModel(pair.Key, pair.Value, Load) { IsSelected = !unticked.Contains(pair.Key) })
            .ToList();
    }

    private void Load()
    {
        var included = Characters.Where(toggle => toggle.IsSelected).Select(toggle => toggle.CharacterId).ToHashSet(StringComparer.Ordinal);
        var period = Period.Current();
        var threshold = _preferences.PrimeThreshold;
        Loader.Run(() => _report.Load(period, threshold, included), Apply);
    }

    private void Apply(WealthReportResult result)
    {
        var current = result.Current;

        HasData = current.KnownSecured != 0m || result.Assets.Count > 0;
        Total = UiText.IskOrNotFetched(current.Secured);
        Tiles = WealthBreakdown.Tiles(current, result.Pending, result.Change);
        Slices = WealthBreakdown.Slices(current);
        Legend = WealthBreakdown.Legend(current);
        History = result.History;
        HistoryFrom = result.From;
        HistoryUntil = result.Until;
        HistoryShowsTimes = result.Resolution == HistoryResolution.Hourly;
        HistoryRange = RangeText(result);
        Changes = WealthBreakdown.Changes(result.ChangeByKind);
        ChangeTotal = UiText.SignedShortIsk(result.ChangeByKind?.Total);
        _assets = result.Assets;
        BuildPlaceFilter();
        ApplyFilter();
    }

    // The measurements the line starts and ends at, not the period: they are what the change compares.
    private static string RangeText(WealthReportResult result)
    {
        if (result.History.Count == 0)
        {
            return "";
        }

        return UiText.WealthHistoryRange(result.History[0].Time, result.History[^1].Time, result.Change.FromFirstMeasurement);
    }

    private void BuildPlaceFilter()
    {
        var allPlaces = new FilterOptionViewModel(null, UiText.AllPlaces);
        PlaceOptions = [allPlaces, .. _assets.GroupBy(PlaceKey).OrderBy(group => group.First().PlaceName, StringComparer.CurrentCulture)
            .Select(group => new FilterOptionViewModel(group.Key, group.First().PlaceName))];
        SelectedPlace = PlaceOptions.FirstOrDefault(option => option.Key == SelectedPlace?.Key) ?? allPlaces;
    }

    private void ApplyFilter()
    {
        var visible = _assets
            .Where(row => SelectedPlace?.Key is not { } place || PlaceKey(row) == place)
            .Where(row => ShowAllItems || row.IsPrime)
            .Select(row => new AssetRowViewModel(row))
            .ToList();

        Table.SetRows(visible);
        CountText = UiText.AssetCount(visible.Count, _assets.Count);
    }

    private static string PlaceKey(AssetListRow row)
    {
        return row.PlaceId?.ToString(CultureInfo.InvariantCulture) ?? UnknownPlaceKey;
    }
}
