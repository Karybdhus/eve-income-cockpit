using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Colonies;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.App.ViewModels.Ratting;

namespace EveIncomeCockpit.App.ViewModels.Colonies;

/// <summary>
/// The planetary industry page: proven PI income, PI costs, colonies and the next extractor end; every colony with its
/// state; the largest PI market sales and what the colonies hold.
/// </summary>
public sealed partial class ColonyPageViewModel : ViewModelBase, IRefreshOnShow
{
    private const int ListCount = 10;

    private readonly ColonyReport _report;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<ColonyRowViewModel> _colonies = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _sold = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _stored = [];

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

    public void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        Load();
    }

    private void Load()
    {
        var result = _report.Load(Period.Current());
        var now = _report.Clock.GetUtcNow();

        HasColonies = result.HasColonies;
        Tiles = TilesOf(result, now);
        Colonies = result.Colonies.Select(row => ColonyRowViewModel.Of(row, now)).ToList();
        Sold = Rows(result.Sold);
        Stored = Rows(result.Stored);
        OnPropertyChanged(nameof(HasNoSales));
    }

    private static List<HighlightRowViewModel> Rows(IReadOnlyList<ProductRow> rows)
    {
        return rows.Take(ListCount)
            .Select(row => new HighlightRowViewModel(
                row.Units is { } units ? UiText.Quantity(units) : "", row.Name, row.Value is { } value ? UiText.ShortIsk(value) : UiText.Unknown))
            .ToList();
    }

    // Without colonies their figures are unknown, not 0; PI income stays unknown while no sale or tax proves any.
    private List<KpiTileViewModel> TilesOf(ColonyReportResult result, DateTimeOffset now)
    {
        var overview = result.Overview;
        string Known(string value) => HasColonies ? value : UiText.Unknown;
        var next = overview.NextExpiry is { } expiry ? $"{UiText.DateTime(expiry)}" : UiText.Unknown;

        return
        [
            new(UiText.PiIncome, result.ProvenIncome is { } income ? UiText.Isk(income) : UiText.Unknown, UiText.PiIncomeNote),
            new(UiText.PiCosts, UiText.Isk(result.PocoTaxes + result.Construction), UiText.PiCostsNote, UiText.PiCostsDetail(result.PocoTaxes, result.Construction)),
            new(UiText.ColonyCount, Known(UiText.Quantity(overview.Colonies.Count)), UiText.ColonyCountNote,
                HasColonies ? UiText.ExtractorCounts(overview.RunningExtractors, overview.ExpiredExtractors) : ""),
            new(UiText.NextExpiry, HasColonies ? next : UiText.Unknown, UiText.NextExpiryNote,
                overview.NextExpiry is { } end ? UiText.Duration(end - now) : ""),
        ];
    }
}
