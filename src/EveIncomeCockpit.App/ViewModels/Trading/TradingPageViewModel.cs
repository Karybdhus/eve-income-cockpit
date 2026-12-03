using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.App.ViewModels.Provenance;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// The trading page: trading profit, revenue by origin, fees and tied capital; the course by day, the best
/// and worst items, the sales grouped by item, and today's stock by origin, so what is left to sell is in view.
/// </summary>
public sealed partial class TradingPageViewModel : ViewModelBase, IRefreshOnShow
{
    private const int RankedCount = 10;

    private readonly TradingReport _report;
    private readonly ProvenanceReport _stock;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<TradeDay> _days = [];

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

    public TradingPageViewModel(TradingReport report, ProvenanceReport stock, ColumnLayoutStore layout, FeeCalculatorViewModel feeCalculator)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(stock);

        _report = report;
        _stock = stock;
        FeeCalculator = feeCalculator;
        Stock = new StockSectionViewModel(layout);
        Table = new TradeTableViewModel(layout);
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Load();
        LoadStock();
    }

    public PeriodSelectorViewModel Period { get; }

    public FeeCalculatorViewModel FeeCalculator { get; }

    public StockSectionViewModel Stock { get; }

    public TradeTableViewModel Table { get; }

    public void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        Load();
        LoadStock();
        FeeCalculator.Reload();
    }

    private void LoadStock()
    {
        Stock.Show(_stock.Load(withDrops: false).Stock);
    }

    private void Load()
    {
        var result = _report.Load(Period.Current());
        var balance = result.Balance;
        var capital = result.Capital.Total;
        var fees = balance.SalesTax + balance.ListingFees + balance.RunningCosts;

        HasData = result.Items.Count > 0;
        Tiles =
        [
            new(UiText.TradeProfit, UiText.Isk(balance.TradeProfit), UiText.TradeProfitNote, UiText.TradeProfitDetail(balance)),
            new(UiText.MarketRevenue, UiText.Isk(balance.Revenue), UiText.MarketRevenueNote, UiText.RevenueDetail(balance)),
            new(UiText.TradingFees, UiText.Isk(fees), UiText.TradingFeesNote, UiText.TradingFeesDetail(balance)),
            new(UiText.TiedCapital, capital is { } total ? UiText.Isk(total) : UiText.Unknown, UiText.TiedCapitalNote,
                UiText.CapitalDetail(Ratio(balance.TradeProfit, capital), Ratio(result.CostOfGoodsSold, capital))),
        ];
        Days = result.Days;
        var ranked = result.Items.Where(row => row.Profit is not null).OrderByDescending(row => row.Profit).ToList();
        var top = ranked.Take(RankedCount).ToList();
        TopItems = top.Select(row => new RankedItemViewModel(row)).ToList();
        FlopItems = ranked.AsEnumerable().Reverse().Except(top).Take(RankedCount).Select(row => new RankedItemViewModel(row)).ToList();
        HasTaxWarning = balance.SalesWithoutTax > 0;
        TaxWarning = UiText.SalesWithoutTax(balance.SalesWithoutTax);
        Table.SetRows(result.Items.Select(row => new TradeItemRowViewModel(row)).ToList());
    }

    private static decimal? Ratio(decimal value, decimal? capital)
    {
        return capital is > 0m ? value / capital : null;
    }
}
