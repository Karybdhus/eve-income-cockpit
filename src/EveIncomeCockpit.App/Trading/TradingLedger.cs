using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// Every market sale with its result, all broker fees, the courier contracts that cost money, the lots no sale used
/// yet and the lots every sale used, so contract sales can be split by origin too.
/// </summary>
public sealed record TradingLedger(
    IReadOnlyList<TradeResult> Sales,
    IReadOnlyList<BrokerFee> BrokerFees,
    IReadOnlyList<CourierEvent> Couriers,
    IReadOnlyList<Acquisition> UnusedLots)
{
    public IReadOnlyDictionary<string, DisposalCover> CoverBySale { get; init; } = new Dictionary<string, DisposalCover>();

    public TradingBalance BalanceOf(ReportingPeriod period)
    {
        return TradingBalance.Of(Sales, BrokerFees, Couriers, period);
    }
}
