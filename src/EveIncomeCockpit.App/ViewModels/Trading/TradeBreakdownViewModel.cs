using EveIncomeCockpit.App.Trading;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// The card that adds up the trading profit: first the sales with what they cost, then the fees that count on the day
/// they were paid. Lines that only matter now and then (refunds, contracts, untraceable fees) appear when they hold an amount.
/// </summary>
public sealed class TradeBreakdownViewModel
{
    public TradeBreakdownViewModel(TradingReportResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var parts = result.Breakdown;

        Sales =
        [
            Line(UiText.BreakdownRevenue, parts.Revenue),
            Line(UiText.BreakdownPurchaseCost, parts.PurchaseCost),
            Line(UiText.BreakdownSalesTax, parts.SalesTax),
            Line(UiText.BreakdownSoldListingFees, parts.SoldListingFees),
            Line(UiText.BreakdownSalesProfit, parts.SalesProfit) with { IsTotal = true },
        ];
        Running =
        [
            Line(UiText.BreakdownSalesProfit, parts.SalesProfit),
            Line(UiText.BreakdownOpenSellFees, parts.OpenSellListingFees),
            Line(UiText.BreakdownOpenBuyFees, parts.OpenBuyListingFees),
            Line(UiText.BreakdownPriceChanges, parts.PriceChangeFees),
            .. Occasional(UiText.BreakdownUnknownFees, parts.UnknownFees),
            .. Occasional(UiText.BreakdownRefunds, parts.Refunds),
            .. Occasional(UiText.BreakdownContracts, result.OtherTradeProfit),
            Line(UiText.TradeProfit, result.TradeProfit) with { IsTotal = true },
        ];
    }

    public IReadOnlyList<BreakdownLineViewModel> Sales { get; }

    public IReadOnlyList<BreakdownLineViewModel> Running { get; }

    private static BreakdownLineViewModel Line(string label, decimal amount)
    {
        return new BreakdownLineViewModel(label, UiText.Isk(amount));
    }

    private static IEnumerable<BreakdownLineViewModel> Occasional(string label, decimal amount)
    {
        return amount == 0m ? [] : [Line(label, amount)];
    }
}
