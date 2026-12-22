using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// The market result of one period. Only purchased units are trading: their profit after tax, listing fee and cost
/// basis, minus running costs (other broker fees less GM refunds, deducted once on the day they were paid).
/// Units of every other origin earn their own income after their own share of tax and fees: opening stock (its own
/// category; the estimate is only wealth), drops (loot), industry output (after its production cost) and own production (by item type). Sales tax and listing fees
/// are the trading part; the rest is shown apart. Courier rewards are no trading cost: hauling also moves ships and fittings, so they reduce the overall income only. Received courier collateral is shown, never counted as profit.
/// </summary>
public sealed record TradingBalance(
    IReadOnlyDictionary<SaleKind, decimal> RevenueByKind,
    IReadOnlyDictionary<SaleKind, decimal> ProfitByKind,
    decimal SalesTax,
    decimal ListingFees,
    decimal ProfitFromOpeningStock,
    decimal BrokerFees,
    decimal CourierRewards,
    decimal CollateralReceived,
    int SalesWithoutTax,
    int SalesWithUnknownProfit)
{
    public decimal Revenue => RevenueByKind.Values.Sum();

    public decimal ProfitOf(SaleKind kind) => ProfitByKind.GetValueOrDefault(kind);

    /// <summary>Sales tax and listing fees of units that are not trading (opening stock, drops, own production), negative.</summary>
    public decimal NonTradeCosts { get; init; }

    /// <summary>Profit of the purchased units after tax and listing fee, before running costs.</summary>
    public decimal TradeSalesProfit { get; init; }

    /// <summary>Own purchases that characters outside trading resold, after tax and fees and their cost: no trading.</summary>
    public decimal ResaleProfit { get; init; }

    /// <summary>Drop units sold after tax and fees: loot.</summary>
    public decimal DropProfit { get; init; }

    /// <summary>Industry output sold after tax, fees and its production cost.</summary>
    public decimal IndustryProfit { get; init; }

    /// <summary>Loyalty store items sold after tax, fees, store ISK and recipe cost.</summary>
    public decimal StoreProfit { get; init; }

    /// <summary>Own production sold after tax and fees, by item type, so it can be counted by what it is.</summary>
    public IReadOnlyDictionary<int, decimal> ProductionByType { get; init; } = new Dictionary<int, decimal>();

    /// <summary>
    /// Revenue of the sales whose profit is unknown (a lot without a unit price, such as a mixed contract, or no linked
    /// sales tax). Their profit is in no figure, so it must be named instead of silently missing.
    /// </summary>
    public decimal UnknownProfitRevenue { get; init; }

    /// <summary>GM refunds of broker fees in the period, positive; already part of <see cref="BrokerFees"/>.</summary>
    public decimal RefundedFees { get; init; }

    public decimal TradeProfit => TradeSalesProfit + BrokerFees;

    public static TradingBalance Of(IReadOnlyList<TradeResult> sales, IEnumerable<BrokerFee> brokerFees, IEnumerable<CourierEvent> couriers, ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(sales);
        ArgumentNullException.ThrowIfNull(brokerFees);
        ArgumentNullException.ThrowIfNull(couriers);
        ArgumentNullException.ThrowIfNull(period);

        var inPeriod = sales.Where(sale => period.Contains(sale.Sale.Date)).ToList();
        var courierEvents = couriers.Where(courier => period.Contains(courier.At)).ToList();
        var withProfit = inPeriod.Where(sale => sale.Profit is not null).ToList();

        return new TradingBalance(
            inPeriod.GroupBy(sale => sale.Kind).ToDictionary(group => group.Key, group => group.Sum(sale => sale.Revenue)),
            withProfit.GroupBy(sale => sale.Kind).ToDictionary(group => group.Key, group => group.Sum(sale => sale.Profit!.Value)),
            inPeriod.Sum(sale => sale.TradePart(sale.Tax ?? 0m)),
            inPeriod.Sum(sale => sale.TradePart(sale.ListingFee)),
            withProfit.Sum(sale => sale.ProfitFromOpeningStock!.Value),
            brokerFees.Where(fee => period.Contains(fee.At)).Sum(fee => fee.Amount),
            -courierEvents.Sum(courier => courier.RewardPaid),
            courierEvents.Sum(courier => courier.CollateralReceived),
            inPeriod.Count(sale => sale.Tax is null),
            inPeriod.Count(sale => sale.Profit is null))
        {
            UnknownProfitRevenue = inPeriod.Where(sale => sale.Profit is null).Sum(sale => sale.Revenue),
            NonTradeCosts = inPeriod.Sum(sale => (sale.Tax ?? 0m) + sale.ListingFee - sale.TradePart((sale.Tax ?? 0m) + sale.ListingFee)),
            TradeSalesProfit = withProfit.Sum(sale => sale.TradeProfit!.Value),
            ResaleProfit = withProfit.Sum(sale => sale.ResaleProfit!.Value),
            DropProfit = withProfit.Sum(sale => sale.DropProceeds!.Value),
            IndustryProfit = withProfit.Sum(sale => sale.IndustryProfit!.Value),
            StoreProfit = withProfit.Sum(sale => sale.StoreProfit!.Value),
            ProductionByType = withProfit
                .Where(sale => sale.ProductionProceeds is not 0m)
                .GroupBy(sale => sale.Sale.TypeId)
                .ToDictionary(group => group.Key, group => group.Sum(sale => sale.ProductionProceeds!.Value)),
        };
    }
}
