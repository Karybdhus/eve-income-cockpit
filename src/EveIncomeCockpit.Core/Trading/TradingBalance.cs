using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// The trading result of one period. Sale profits carry their sales tax and listing fee; other broker fees and courier rewards are
/// running costs deducted once on the day they were paid. Drop sales are loot, every other sale is trade
/// profit, opening stock included (its real sale price minus tax; the estimate is only wealth), and how much of
/// it came from opening stock is kept apart so it can be named. Received courier collateral is
/// shown, never counted as profit.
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

    /// <summary>Profit of the sales themselves, after sales tax, before running costs.</summary>
    public decimal SalesProfit => ProfitOf(SaleKind.Trade) + ProfitOf(SaleKind.Mixed) + ProfitOf(SaleKind.OpeningStock);

    /// <summary>Broker fees and courier rewards, negative.</summary>
    public decimal RunningCosts => BrokerFees + CourierRewards;

    public decimal TradeProfit => SalesProfit + RunningCosts;

    public decimal DropProfit => ProfitOf(SaleKind.Drop);

    public static TradingBalance Of(IReadOnlyList<TradeResult> sales, IEnumerable<BrokerFee> brokerFees, IEnumerable<CourierEvent> couriers, ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(sales);
        ArgumentNullException.ThrowIfNull(brokerFees);
        ArgumentNullException.ThrowIfNull(couriers);
        ArgumentNullException.ThrowIfNull(period);

        var inPeriod = sales.Where(sale => period.Contains(sale.Sale.Date)).ToList();
        var courierEvents = couriers.Where(courier => period.Contains(courier.At)).ToList();

        return new TradingBalance(
            inPeriod.GroupBy(sale => sale.Kind).ToDictionary(group => group.Key, group => group.Sum(sale => sale.Revenue)),
            inPeriod.Where(sale => sale.Profit is not null).GroupBy(sale => sale.Kind).ToDictionary(group => group.Key, group => group.Sum(sale => sale.Profit!.Value)),
            inPeriod.Sum(sale => sale.Tax ?? 0m),
            inPeriod.Sum(sale => sale.ListingFee),
            inPeriod.Sum(sale => sale.ProfitFromOpeningStock ?? 0m),
            brokerFees.Where(fee => period.Contains(fee.At)).Sum(fee => fee.Amount),
            -courierEvents.Sum(courier => courier.RewardPaid),
            courierEvents.Sum(courier => courier.CollateralReceived),
            inPeriod.Count(sale => sale.Tax is null),
            inPeriod.Count(sale => sale.Profit is null));
    }
}
