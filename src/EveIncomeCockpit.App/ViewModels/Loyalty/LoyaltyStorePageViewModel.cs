using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Loyalty;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Loyalty;

/// <summary>
/// The LP store page: store profit, LP spent and received, ISK per LP; profit by day; points per corporation; every
/// detected purchase and every sale of store items of the period.
/// </summary>
public sealed partial class LoyaltyStorePageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    public PageLoader Loader { get; } = new();

    private readonly LoyaltyStoreReport _report;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<ChartColumn> _profitColumns = [];

    [ObservableProperty]
    private BucketSize _slotSize;

    [ObservableProperty]
    private bool _hasSales;

    [ObservableProperty]
    private bool _hasPurchases;

    [ObservableProperty]
    private bool _hasLoyalty;

    public LoyaltyStorePageViewModel(LoyaltyStoreReport report, ColumnLayoutStore layout)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        Purchases = new StorePurchasesTableViewModel(layout);
        Sales = new StoreSalesTableViewModel(layout);
        Corporations = new LoyaltyCorporationsTableViewModel(layout);
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Load();
    }

    public PeriodSelectorViewModel Period { get; }

    public StorePurchasesTableViewModel Purchases { get; }

    public StoreSalesTableViewModel Sales { get; }

    public LoyaltyCorporationsTableViewModel Corporations { get; }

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

    private void Apply(LoyaltyStoreReportResult result)
    {
        HasSales = result.Sales.Count > 0;
        HasPurchases = result.Purchases.Count > 0;
        HasLoyalty = result.LpReceived is not null;
        Tiles = TilesOf(result);
        SlotSize = result.SlotSize;
        ProfitColumns = result.ProfitBySlot.Select(slot => new ChartColumn(slot.Start, slot.Profit)).ToList();
        Purchases.SetRows(result.Purchases.Select(row => new StorePurchaseRowViewModel(row)).ToList());
        Sales.SetRows(result.Sales.Select(row => new StoreSaleRowViewModel(row)).ToList());
        Corporations.SetRows(result.Corporations.Select(row => new LoyaltyCorporationRowViewModel(row)).ToList());
    }

    // Profit and spent LP come from the synced wallet and assets: a period without purchases or sales is 0. Received LP
    // are "not fetched" until a balance was read.
    private static List<KpiTileViewModel> TilesOf(LoyaltyStoreReportResult result)
    {
        return
        [
            new(UiText.StoreProfit, UiText.Isk(result.Profit), UiText.StoreProfitNote) { Hint = UiText.StoreProfitHint },
            new(UiText.StoreLpSpent, UiText.Quantity(result.LpSpent) + " LP", UiText.StoreLpSpentNote) { Hint = UiText.StorePurchasesHint },
            new(UiText.StoreLpReceived, result.LpReceived is { } points ? UiText.Quantity(points) + " LP" : UiText.NotFetched, UiText.StoreLpReceivedNote,
                UiText.StoreLpReceivedDetail(result.UnassignedLp))
            {
                Hint = UiText.StoreLoyaltyHint,
            },
            new(UiText.StoreIskPerLp, result.Sales.Count == 0 ? UiText.NoStoreSalesShort : UiText.IskPerLp(result.IskPerLp), UiText.StoreIskPerLpNote),
        ];
    }
}
