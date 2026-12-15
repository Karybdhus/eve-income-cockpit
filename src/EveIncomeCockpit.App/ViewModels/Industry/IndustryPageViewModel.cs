using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels.Income;

namespace EveIncomeCockpit.App.ViewModels.Industry;

/// <summary>
/// The industry page with four tabs: the result of sold output, the job list, the blueprint library and the
/// structure profiles.
/// </summary>
public sealed partial class IndustryPageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    public PageLoader Loader { get; } = new();

    private readonly IndustryReport _report;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsResultTab), nameof(IsJobsTab), nameof(IsLibraryTab), nameof(IsStructuresTab))]
    private IndustryTab _tab = IndustryTab.Result;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private bool _hasProducts;

    [ObservableProperty]
    private bool _hasUnknownProductCost;

    [ObservableProperty]
    private bool _hasJobs;

    [ObservableProperty]
    private bool _hasBlueprints;

    [ObservableProperty]
    private string _libraryValue = "";

    public IndustryPageViewModel(IndustryReport report, ColumnLayoutStore layout)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        Products = new ProductTableViewModel(layout);
        Jobs = new IndustryJobsTableViewModel(layout);
        Library = new BlueprintTableViewModel(layout);
        Structures = new StructureEditorViewModel(report, Load);
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Load();
    }

    public PeriodSelectorViewModel Period { get; }

    public ProductTableViewModel Products { get; }

    public IndustryJobsTableViewModel Jobs { get; }

    public BlueprintTableViewModel Library { get; }

    public StructureEditorViewModel Structures { get; }

    public bool IsResultTab => Tab == IndustryTab.Result;

    public bool IsJobsTab => Tab == IndustryTab.Jobs;

    public bool IsLibraryTab => Tab == IndustryTab.Library;

    public bool IsStructuresTab => Tab == IndustryTab.Structures;

    public void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        Load();
    }

    [RelayCommand]
    private void ShowTab(IndustryTab tab)
    {
        Tab = tab;
    }

    private void Load()
    {
        var period = Period.Current();
        Loader.Run(() => _report.Load(period), Apply);
    }

    private void Apply(IndustryReportResult result)
    {
        Tiles = TilesOf(result);
        Products.SetRows(result.Products.Select(product => new ProductRowViewModel(product)).ToList());
        Jobs.SetRows(result.Jobs.Select(job => new IndustryJobRowViewModel(job)).ToList());
        Library.SetRows(result.Library.Select(blueprint => new BlueprintRowViewModel(blueprint)).ToList());
        HasProducts = result.Products.Count > 0;
        HasUnknownProductCost = result.Products.Any(product => product.Result.Cost is null);
        HasJobs = result.Jobs.Count > 0;
        HasBlueprints = result.Library.Count > 0;
        LibraryValue = UiText.LibraryNpcValue(result.Library.Sum(row => row.NpcValue ?? 0m));
        Structures.Load();
    }

    // The figures come from the synced wallet: a period without industry activity earned 0.
    private static List<KpiTileViewModel> TilesOf(IndustryReportResult result)
    {
        var balance = result.Balance;
        static string Amount(decimal value) => UiText.Isk(value);
        var profitDetail = balance.HasActivity ? UiText.IndustryProfitDetail(balance) : "";
        var unknownSales = UiText.SalesWithUnknownCost(balance.SalesWithUnknownCost);
        var unknownLosses = UiText.CancelledWithUnknownCost(balance.CancelledWithUnknownCost);

        return
        [
            new(UiText.IndustryProfit, Amount(balance.Profit), UiText.IndustryProfitNote, string.Join(Environment.NewLine, new[] { profitDetail, unknownSales, unknownLosses }.Where(line => line.Length > 0))),
            new(UiText.IndustryRevenue, Amount(balance.Revenue), UiText.IndustryRevenueNote),
            new(UiText.IndustryJobFees, Amount(balance.ProductionFees), UiText.IndustryJobFeesNote),
            new(UiText.UnsoldOutput, result.UnsoldValue is { } value ? UiText.Isk(value) : UiText.NotFetched, UiText.UnsoldOutputNote,
                result.UnsoldValue == 0m ? "" : UiText.UnsoldOutputCost(result.UnsoldCost)) { Hint = result.UnsoldValue is null ? UiText.NotFetchedPriceReason : "" },
        ];
    }
}

/// <summary>The tabs of the industry page.</summary>
public enum IndustryTab
{
    Result,
    Jobs,
    Library,
    Structures,
}
