namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Goods handed from one own character to another by contract: the purchased lots move with their origin and cost
/// into the receiver's pool. It is neither a sale nor income.
/// </summary>
public sealed record LotTransfer(string TransferId, int TypeId, long Quantity, DateTimeOffset At, string FromPool, string ToPool);
