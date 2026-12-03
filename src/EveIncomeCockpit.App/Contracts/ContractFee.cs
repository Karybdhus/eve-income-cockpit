namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// A fee or tax the journal booked for one contract (broker fee, contract sales tax), negative, on its own day.
/// </summary>
public sealed record ContractFee(long ContractId, DateTimeOffset At, decimal Amount);
