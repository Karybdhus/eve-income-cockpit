namespace EveIncomeCockpit.Core.Wallet;

/// <summary>
/// One wallet journal entry exactly as ESI reported it for the wallet owner. Amounts are wallet deltas;
/// missing values stay null instead of becoming 0.
/// </summary>
public sealed record JournalEntry(
    long Id,
    long OwnerCharacterId,
    DateTimeOffset Date,
    string RefType,
    decimal? Amount,
    decimal? Balance,
    long? FirstPartyId,
    long? SecondPartyId,
    long? ContextId,
    string? ContextIdType,
    string Description,
    string? Reason,
    decimal? Tax,
    long? TaxReceiverId);
