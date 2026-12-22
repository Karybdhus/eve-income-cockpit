namespace EveIncomeCockpit.Core.Wallet;

/// <summary>
/// One market transaction as ESI reported it. Its journal entries (the sale, or the payment of an instant purchase) name
/// <see cref="TransactionId"/> as their context; <see cref="JournalRefId"/> points at another entry and is not a link.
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
