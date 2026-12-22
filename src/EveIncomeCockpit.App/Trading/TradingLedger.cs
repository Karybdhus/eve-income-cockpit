using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// Every market sale with its result, all broker fees and their GM refunds, the courier contracts that cost money, the lots no sale used
/// yet and the lots every sale used, so contract sales can be split by origin too.
/// </summary>
public sealed record TradingLedger(
    IReadOnlyList<TradeResult> Sales,
    IReadOnlyList<BrokerFee> BrokerFees,
    IReadOnlyList<CourierEvent> Couriers,
    IReadOnlyList<Acquisition> UnusedLots)
{
    public IReadOnlyDictionary<string, DisposalCover> CoverBySale { get; init; } = new Dictionary<string, DisposalCover>();

    /// <summary>The industry jobs with their costing facts and FIFO steps.</summary>
    public IndustrySteps Industry { get; init; } = IndustrySteps.None;

    /// <summary>Bought planetary goods, a cost of planetary industry instead of trade stock.</summary>
    public IReadOnlyList<PlanetaryPurchase> PlanetaryPurchases { get; init; } = [];

    /// <summary>The detected loyalty point store purchases with their costs.</summary>
    public StoreResults Store { get; init; } = StoreResults.None;

    /// <summary>The account levels of planetary goods, for the output measured in the assets.</summary>
    public IReadOnlyList<AccountLevel> PlanetaryLevels { get; init; } = [];

    /// <summary>GM refunds of broker fees: they reduce the running fees on the day they were paid back.</summary>
    public IReadOnlyList<FeeRefund> FeeRefunds { get; init; } = [];

    /// <summary>Every broker fee by the order it was paid for; the running parts add up to <see cref="BrokerFees"/>.</summary>
    public IReadOnlyList<OrderFee> OrderFees { get; init; } = [];

    /// <summary>Manufacturing and reaction jobs with output: their fees are part of its cost. A cancelled job has none, so its fees are running costs.</summary>
    public IReadOnlySet<long> ProductionJobIds => Industry.Jobs.Where(job => IndustryJobLots.IsProduction(job) && !CancelledJobLoss.IsCancelledProduction(job)).Select(job => job.JobId).ToHashSet();

    /// <summary>Materials lost in jobs cancelled during the period.</summary>
    public CancelledJobLoss CancelledLossOf(ReportingPeriod period)
    {
        return CancelledJobLoss.Of(Industry.Jobs, Industry.Consumption, CoverBySale, period);
    }

    /// <summary>The purchase cost of watched goods used up in the period, by type; units from other lots cost nothing.</summary>
    public IReadOnlyList<(int TypeId, decimal Cost)> ConsumedCostsOf(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        return CoverBySale.Values
            .Where(cover => ConsumedGoodsStore.IsConsumption(cover.Disposal.SaleId) && period.Contains(cover.Disposal.At))
            .Select(cover => (cover.Disposal.TypeId, Cost: (cover.CostFrom(LotOrigin.MarketPurchase) ?? 0m) + (cover.CostFrom(LotOrigin.ContractPurchase) ?? 0m)))
            .Where(item => item.Cost != 0m)
            .ToList();
    }

    /// <summary>Dropped recipe items used up by store purchases in the period, at their value: loot on the purchase day.</summary>
    public IReadOnlyList<(DateTimeOffset At, decimal Value)> StoreLootOf(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        return Store.Purchases
            .Where(result => period.Contains(result.Purchase.At) && result.DroppedValue is > 0m)
            .Select(result => (result.Purchase.At, result.DroppedValue!.Value))
            .ToList();
    }

    public TradingBalance BalanceOf(ReportingPeriod period)
    {
        var refunds = FeeRefunds.Select(refund => new BrokerFee(refund.At, refund.Amount));

        return TradingBalance.Of(Sales, BrokerFees.Concat(refunds), Couriers, period) with
        {
            RefundedFees = FeeRefunds.Where(refund => period.Contains(refund.At)).Sum(refund => refund.Amount),
        };
    }
}
