using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// The trading page: trading profit, revenue by origin, fees and tied capital; the course by day, the best
/// and worst items and the sales grouped by item or listed by time. Today's stock has a page of its own.
/// </summary>
public sealed partial class TradingPageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{

    public string CourseTitle => UiText.CourseBy(SlotSize);
    public PageLoader Loader { get; } = new();

    private const int RankedCount = 10;

    private readonly TradingReport _report;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<TradeSlot> _slots = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CourseTitle))]
    private BucketSize _slotSize = BucketSize.Day;

    [ObservableProperty]
    private IReadOnlyList<RankedItemViewModel> _topItems = [];

    [ObservableProperty]
    private IReadOnlyList<RankedItemViewModel> _flopItems = [];

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private string _taxWarning = "";

    [ObservableProperty]
    private bool _hasTaxWarning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsByItem))]
    private bool _isByTime;

    public TradingPageViewModel(TradingReport report, ColumnLayoutStore layout, FeeCalculatorViewModel feeCalculator)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        FeeCalculator = feeCalculator;
        Table = new TradeTableViewModel(layout);
        SalesTable = new TradeSalesTableViewModel(layout);
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Load();
    }

    public PeriodSelectorViewModel Period { get; }

    public FeeCalculatorViewModel FeeCalculator { get; }

    public TradeTableViewModel Table { get; }

    public TradeSalesTableViewModel SalesTable { get; }

    public bool IsByItem => !IsByTime;

    [RelayCommand]
    private void ShowByItem()
    {
        IsByTime = false;
    }

    [RelayCommand]
    private void ShowByTime()
    {
        IsByTime = true;
    }

    public void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        Load();
        FeeCalculator.Reload();
    }

    private void Load()
    {
        var period = Period.Current();
        Loader.Run(() => _report.Load(period), Apply);
    }

    private void Apply(TradingReportResult result)
    {
        var balance = result.Balance;
        var capital = result.Capital.Total;
        var fees = balance.SalesTax + balance.ListingFees + balance.BrokerFees;

        HasData = result.Items.Count > 0;
        Tiles =
        [
            new(UiText.TradeProfit, UiText.Isk(result.TradeProfit), UiText.TradeProfitNote, UiText.TradeProfitDetail(balance, result.OtherTradeProfit)),
            new(UiText.MarketRevenue, UiText.Isk(balance.Revenue), UiText.MarketRevenueNote, UiText.RevenueDetail(balance)),
            new(UiText.TradingFees, UiText.Isk(fees), UiText.TradingFeesNote, UiText.TradingFeesDetail(balance)),
            new(UiText.TiedCapital, capital is { } total ? UiText.Isk(total) : UiText.NotFetched, UiText.TiedCapitalNote,
                capital == 0m ? "" : UiText.CapitalDetail(Ratio(result.TradeProfit, capital), Ratio(result.CostOfGoodsSold, capital))) { Hint = capital is null ? UiText.NotFetchedOrdersReason : "" },
        ];
        Slots = result.Slots;
        SlotSize = result.SlotSize;
        var ranked = result.Items.Where(row => row.TradeProfit is not null).OrderByDescending(row => row.TradeProfit).ToList();
        var top = ranked.Take(RankedCount).ToList();
        TopItems = top.Select(row => new RankedItemViewModel(row)).ToList();
        FlopItems = ranked.AsEnumerable().Reverse().Except(top).Take(RankedCount).Select(row => new RankedItemViewModel(row)).ToList();
        HasTaxWarning = balance.SalesWithoutTax > 0;
        TaxWarning = UiText.SalesWithoutTax(balance.SalesWithoutTax);
        Table.SetRows(result.Items.Select(row => new TradeItemRowViewModel(row)).ToList());
        SalesTable.SetRows(result.Sales.Select(row => new TradeSaleRowViewModel(row)).ToList());
    }

    private static decimal? Ratio(decimal value, decimal? capital)
    {
        return capital is > 0m ? value / capital : null;
    }
}
