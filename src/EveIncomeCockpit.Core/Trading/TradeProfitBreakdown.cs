using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// How the trading profit of a period comes about, line by line: the traded units sold with what they cost, their tax
/// and their listing fee, then the fees that are running costs of the period, by what they were paid for. Costs are
/// negative, so the lines add up to the profit. Sales without a known profit are in no line.
/// </summary>
public sealed record TradeProfitBreakdown(
    decimal Revenue,
    decimal PurchaseCost,
    decimal SalesTax,
    decimal SoldListingFees,
    decimal OpenSellListingFees,
    decimal OpenBuyListingFees,
    decimal PriceChangeFees,
    decimal UnknownFees,
    decimal Refunds)
{
    /// <summary>What the sales earned, before any running fee.</summary>
    public decimal SalesProfit => Revenue + PurchaseCost + SalesTax + SoldListingFees;

    public decimal Total => SalesProfit + OpenSellListingFees + OpenBuyListingFees + PriceChangeFees + UnknownFees + Refunds;

    public static TradeProfitBreakdown Of(IEnumerable<TradeResult> sales, IEnumerable<OrderFee> fees, IEnumerable<FeeRefund> refunds, ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(sales);
        ArgumentNullException.ThrowIfNull(fees);
        ArgumentNullException.ThrowIfNull(refunds);
        ArgumentNullException.ThrowIfNull(period);

        var known = sales.Where(sale => sale.TradeProfit is not null && period.Contains(sale.Sale.Date)).ToList();
        var running = fees.Where(fee => period.Contains(fee.At)).ToLookup(fee => fee.Kind, fee => fee.Running);

        var revenue = known.Sum(sale => sale.TradeRevenue);
        var tax = known.Sum(sale => sale.TradePart(sale.Tax!.Value));
        var listing = known.Sum(sale => sale.TradePart(sale.ListingFee));
        var profit = known.Sum(sale => sale.TradeProfit!.Value);

        return new TradeProfitBreakdown(
            revenue,
            profit - revenue - tax - listing,
            tax,
            listing,
            running[OrderFeeKind.NewSellOrder].Sum(),
            running[OrderFeeKind.NewBuyOrder].Sum(),
            running[OrderFeeKind.PriceChange].Sum(),
            running[OrderFeeKind.Unknown].Sum(),
            refunds.Where(refund => period.Contains(refund.At)).Sum(refund => refund.Amount));
    }
}
