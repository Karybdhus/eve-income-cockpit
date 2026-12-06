using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;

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

    /// <summary>GM refunds of broker fees: they reduce the running fees on the day they were paid back.</summary>
    public IReadOnlyList<FeeRefund> FeeRefunds { get; init; } = [];

    /// <summary>Manufacturing and reaction jobs with output: their fees are part of its cost. A cancelled job has none, so its fees are running costs.</summary>
    public IReadOnlySet<long> ProductionJobIds => Industry.Jobs.Where(job => IndustryJobLots.IsProduction(job) && !CancelledJobLoss.IsCancelledProduction(job)).Select(job => job.JobId).ToHashSet();

    /// <summary>Materials lost in jobs cancelled during the period.</summary>
    public CancelledJobLoss CancelledLossOf(ReportingPeriod period)
    {
        return CancelledJobLoss.Of(Industry.Jobs, Industry.Consumption, CoverBySale, period);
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
