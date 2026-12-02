namespace EveIncomeCockpit.Core.Wallet;

/// <summary>
/// One market transaction as ESI reported it. Linked to its journal entry through <see cref="JournalRefId"/>.
/// </summary>
public sealed record WalletTransaction(
    long TransactionId,
    long OwnerCharacterId,
    DateTimeOffset Date,
    int TypeId,
    int Quantity,
    decimal UnitPrice,
    long ClientId,
    long LocationId,
    bool IsBuy,
    bool IsPersonal,
    long JournalRefId);
