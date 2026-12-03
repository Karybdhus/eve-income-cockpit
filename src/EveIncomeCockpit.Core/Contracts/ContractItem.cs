namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// One line of a contract. Included items are offered by the issuer, the others are asked from the acceptor.
/// </summary>
public sealed record ContractItem(long RecordId, int TypeId, long Quantity, bool IsIncluded);
