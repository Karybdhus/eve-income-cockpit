using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// Every market sale with its result, all broker fees, the courier contracts that cost money, and the lots no sale used yet.
/// </summary>
public sealed record TradingLedger(
    IReadOnlyList<TradeResult> Sales,
    IReadOnlyList<BrokerFee> BrokerFees,
    IReadOnlyList<CourierEvent> Couriers,
    IReadOnlyList<Acquisition> UnusedLots)
{
    public TradingBalance BalanceOf(ReportingPeriod period)
    {
        return TradingBalance.Of(Sales, BrokerFees, Couriers, period);
    }
}
