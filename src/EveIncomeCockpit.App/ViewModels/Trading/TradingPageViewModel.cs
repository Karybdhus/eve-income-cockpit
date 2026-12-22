using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// The trading page: trading profit, revenue by origin, fees and tied capital; the course by day, the best
/// and worst items and the sales grouped by item or listed by time, or the fees. A click on a chart column narrows the tables to it. Today's stock has a page of its own.
/// </summary>
public sealed partial class TradingPageViewModel : PeriodReportPageViewModel<TradingReportResult>
{

    public string CourseTitle => UiText.CourseBy(SlotSize);
    private const int RankedCount = 10;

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
    private bool _hasSales;

    [ObservableProperty]
    private TradeBreakdownViewModel? _breakdown;

    [ObservableProperty]
    private string _taxWarning = "";

    [ObservableProperty]
    private bool _hasTaxWarning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsByItem), nameof(IsByTime), nameof(IsFees))]
    private TradeTableView _tableView;

    /// <summary>The chart column the tables are narrowed to; null shows the whole period.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedSlot), nameof(SelectedSlotText))]
    private DateTime? _selectedSlot;

    private readonly UserPreferences _preferences;

    private TradingReportResult? _result;

    public TradingPageViewModel(TradingReport report, ColumnLayoutStore layout, UserPreferences preferences, FeeCalculatorViewModel feeCalculator)
        : base(report)
    {
        ArgumentNullException.ThrowIfNull(report);

        _preferences = preferences;
        FeeCalculator = feeCalculator;
        Table = new TradeTableViewModel(layout);
        SalesTable = new TradeSalesTableViewModel(layout);
        FeesTable = new TradeFeesTableViewModel(layout);
        Load();
    }

    public FeeCalculatorViewModel FeeCalculator { get; }

    public TradeTableViewModel Table { get; }

    public TradeSalesTableViewModel SalesTable { get; }

    public TradeFeesTableViewModel FeesTable { get; }

    /// <summary>Whether the breakdown card is unfolded; kept for the next start.</summary>
    public bool IsBreakdownOpen
    {
        get => _preferences.TradingBreakdownOpen;
        set
        {
            if (value != _preferences.TradingBreakdownOpen)
            {
                _preferences.TradingBreakdownOpen = value;
                OnPropertyChanged();
            }
        }
    }

    public bool IsByItem => TableView == TradeTableView.ByItem;

    public bool IsByTime => TableView == TradeTableView.ByTime;

    public bool IsFees => TableView == TradeTableView.Fees;

    public bool HasSelectedSlot => SelectedSlot is not null;

    public string SelectedSlotText => SelectedSlot is { } start ? UiText.OnlySlot(start, SlotSize) : "";

    [RelayCommand]
    private void ShowByItem()
    {
        TableView = TradeTableView.ByItem;
    }

    [RelayCommand]
    private void ShowByTime()
    {
        TableView = TradeTableView.ByTime;
    }

    [RelayCommand]
    private void ShowFees()
    {
        TableView = TradeTableView.Fees;
    }

    /// <summary>Narrows the tables to one chart column; the same column again, or none, shows the whole period.</summary>
    [RelayCommand]
    private void SelectSlot(DateTime? start)
    {
        SelectedSlot = start == SelectedSlot ? null : start;
        FillTables();
    }

    public override void Refresh()
    {
        base.Refresh();
        FeeCalculator.Reload();
    }

    protected override void Apply(TradingReportResult result)
    {
        var balance = result.Balance;
        var capital = result.Capital.Total;
        var fees = balance.SalesTax + balance.ListingFees + balance.BrokerFees;

        _result = result;
        HasSales = result.Items.Count > 0;
        HasData = HasSales || result.Slots.Count > 0;
        Breakdown = new TradeBreakdownViewModel(result);
        Tiles =
        [
            new(UiText.TradeProfit, UiText.Isk(result.TradeProfit), UiText.TradeProfitNote, UiText.TradeProfitDetail(balance, result.OtherTradeProfit)),
            new(UiText.MarketRevenue, UiText.Isk(balance.Revenue), UiText.MarketRevenueNote, UiText.RevenueDetail(balance)),
            new(UiText.TradingFees, UiText.Isk(fees), UiText.TradingFeesNote, UiText.TradingFeesDetail(balance)),
            new(UiText.TiedCapital, UiText.IskOrNotFetched(capital), UiText.TiedCapitalNote,
                capital == 0m ? "" : UiText.CapitalDetail(Ratio(result.TradeProfit, capital), Ratio(result.CostOfGoodsSold, capital))) { Hint = capital is null ? UiText.NotFetchedOrdersReason : "" },
        ];
        Slots = result.Slots;
        SlotSize = result.SlotSize;
        var ranked = result.Items.Where(row => row.TradeProfit is not null).OrderByDescending(row => row.TradeProfit).ToList();
        var top = ranked.Take(RankedCount).ToList();
        TopItems = top.Select(row => new RankedItemViewModel(row)).ToList();
        FlopItems = ranked.AsEnumerable().Reverse().Except(top).Take(RankedCount).Select(row => new RankedItemViewModel(row)).ToList();
        HasTaxWarning = balance.SalesWithUnknownProfit > 0;
        TaxWarning = UiText.SalesWithUnknownProfit(balance.SalesWithUnknownProfit, balance.UnknownProfitRevenue);
        SelectedSlot = null;
        FillTables();
    }

    private void FillTables()
    {
        if (_result is not { } result)
        {
            return;
        }

        bool IsShown(DateTime start) => SelectedSlot is null || SelectedSlot == start;

        var items = SelectedSlot is { } slot ? result.ItemsBySlot.GetValueOrDefault(slot, []) : result.Items;
        Table.SetRows(items.Select(row => new TradeItemRowViewModel(row)).ToList());
        SalesTable.SetRows(result.Sales.Where(row => IsShown(row.SlotStart)).Select(row => new TradeSaleRowViewModel(row)).ToList());
        FeesTable.SetRows(result.Fees.Where(row => IsShown(row.SlotStart)).Select(row => new TradeFeeRowViewModel(row)).ToList());
    }

    private static decimal? Ratio(decimal value, decimal? capital)
    {
        return capital is > 0m ? value / capital : null;
    }
}
