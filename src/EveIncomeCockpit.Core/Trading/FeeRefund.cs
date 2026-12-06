namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// A GM transfer that refunded an earlier market broker fee of the same character, positive. It corrects the fee
/// on the day it was paid back and is never income.
/// </summary>
public sealed record FeeRefund(long OwnerCharacterId, long JournalRefId, DateTimeOffset At, decimal Amount);
