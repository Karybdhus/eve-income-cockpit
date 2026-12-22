using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Purchases taken straight from other players' sell orders. They are paid at that moment, so the journal holds an
/// escrow entry naming the transaction; a unit bought by a waiting buy order was paid when the order was placed and
/// has no entry of its own. No listing fee was paid for an instant purchase, whatever its price.
/// </summary>
public static class InstantPurchases
{
    public static IReadOnlySet<(long Owner, long TransactionId)> Of(IEnumerable<JournalEntry> journal)
    {
        ArgumentNullException.ThrowIfNull(journal);

        return journal
            .Where(entry => entry.RefType == "market_escrow" && entry.ContextIdType == "market_transaction_id" && entry.ContextId is not null && entry.Amount is < 0m)
            .Select(entry => (entry.OwnerCharacterId, entry.ContextId!.Value))
            .ToHashSet();
    }
}
