using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Colonies;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.App.ViewModels.Ratting;
using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.App.ViewModels.Colonies;

/// <summary>
/// The planetary industry page: proven PI income, PI costs, colonies and the next extractor end; the colonies in one
/// section per character; the largest PI sales by market and contract, the output measured in the assets next to the recipe estimate, and
/// the PI goods in the assets.
/// </summary>
public sealed partial class ColonyPageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    public PageLoader Loader { get; } = new();

    private const int ListCount = 10;

    private readonly ColonyReport _report;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<ColonyCharacterViewModel> _characters = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _sold = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _stored = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _production = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _measured = [];

    [ObservableProperty]
    private string _measuredSummary = "";

    [ObservableProperty]
    private bool _hasColonies;

    public ColonyPageViewModel(ColonyReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Load();
    }

    public PeriodSelectorViewModel Period { get; }

    public bool HasNoSales => Sold.Count == 0;

    public bool HasNoProduction => Production.Count == 0;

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

    private void Apply(ColonyReportResult result)
    {
        var now = _report.Clock.GetUtcNow();

        HasColonies = result.HasColonies;
        Tiles = TilesOf(result, now).Select(tile => tile.ExplainedBy(UiText.NotFetchedReason(DataModule.PlanetaryIndustry))).ToList();
        // Opened sections stay open when the page loads again.
        var expanded = Characters.Where(section => section.IsExpanded).Select(section => section.Name).ToHashSet();
        Characters = ColonyCharacterViewModel.Of(result.Colonies, now, expanded);
        Sold = Rows(result.Sold);
        Stored = Rows(result.Stored);
        Production = Rows(result.DailyProduction);
        Measured = Rows(result.Measured.Products);
        MeasuredSummary = UiText.MeasuredOutputSummary(result.Measured);
        OnPropertyChanged(nameof(HasNoSales));
        OnPropertyChanged(nameof(HasNoProduction));
    }

    private static List<HighlightRowViewModel> Rows(IReadOnlyList<ProductRow> rows)
    {
        return rows.Take(ListCount)
            .Select(row => new HighlightRowViewModel(
                row.Units is { } units ? UiText.Quantity(units) : "", row.Name, row.Value is { } value ? UiText.ShortIsk(value) : UiText.NotFetched))
            .ToList();
    }

    private static string CountsOf(ColonyReportResult result)
    {
        var extractors = UiText.ExtractorCounts(result.Overview.RunningExtractors, result.Overview.ExpiredExtractors);
        var factories = result.Colonies.Select(row => row.Factories).Where(factories => factories.Count > 0).ToList();

        // Running factories are only counted while every colony with factories reported its cycles.
        return factories.Count == 0 || factories.Exists(colony => colony.Running is null)
            ? extractors
            : $"{extractors} · {UiText.FactoryCounts(factories.Sum(colony => colony.Running ?? 0), factories.Sum(colony => colony.Count))}";
    }

    // Without colonies their figures are unknown, not 0; PI income comes from the synced wallet, so a period without
    // sales or tax earned 0.
    private List<KpiTileViewModel> TilesOf(ColonyReportResult result, DateTimeOffset now)
    {
        var overview = result.Overview;
        string Known(string value) => HasColonies ? value : UiText.NotFetched;
        var next = overview.NextExpiry is { } expiry ? UiText.DateTime(expiry) : UiText.NoExtractorRunning;

        return
        [
            new(UiText.PiIncome, UiText.Isk(result.ProvenIncome ?? 0m), UiText.PiIncomeNote),
            new(UiText.PiCosts, UiText.Isk(result.Costs), UiText.PiCostsNote,
                UiText.PiCostsDetail(result.PocoTaxes, result.Construction, result.Purchases, result.UnpricedPurchases)),
            new(UiText.ColonyCount, Known(UiText.Quantity(overview.Colonies.Count)), UiText.ColonyCountNote,
                HasColonies ? CountsOf(result) : ""),
            new(UiText.NextExpiry, HasColonies ? next : UiText.NotFetched, UiText.NextExpiryNote,
                overview.NextExpiry is { } end ? UiText.Duration(end - now) : ""),
        ];
    }
}
