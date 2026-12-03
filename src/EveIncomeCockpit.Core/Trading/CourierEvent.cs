namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Money of a courier contract an own character issued to someone else. A delivered contract costs its
/// reward, a trading cost. A failed one returns the reward and pays out the collateral: recorded, but no profit, because the goods
/// are lost.
/// </summary>
public sealed record CourierEvent(long ContractId, DateTimeOffset At, decimal RewardPaid, decimal CollateralReceived);
