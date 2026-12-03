namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// A broker fee or SCC surcharge, negative, that stays a running cost of trading on the day it was paid: a price
/// change, a fee no order can be traced to, or the listing fee share of units never traded.
/// </summary>
public sealed record BrokerFee(DateTimeOffset At, decimal Amount);
