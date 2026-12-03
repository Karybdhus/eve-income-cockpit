using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// The money a contract brought in, proven by exactly one positive journal entry of an own character that
/// names the contract. Two such entries are a conflict and prove nothing; neither does the status.
/// </summary>
public sealed record ContractPayment(long ContractId, JournalEntry? Entry, bool IsConflict)
{
    private static readonly HashSet<string> ReceiptTypes =
    [
        "contract_price", "contract_price_payment_corp", "contract_reward", "contract_auction_sold",
    ];

    public bool IsPaid => Entry is not null;

    /// <summary>Whether a journal entry can prove a contract receipt at all.</summary>
    public static bool IsReceipt(JournalEntry entry, IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(ownCharacterIds);

        return ReceiptTypes.Contains(entry.RefType) && entry.ContextIdType == "contract_id" && entry.ContextId is not null
            && entry.Amount > 0m && ownCharacterIds.Contains(entry.OwnerCharacterId);
    }

    /// <summary>The payment state of every contract named by a receipt; contracts without one are absent.</summary>
    public static IReadOnlyDictionary<long, ContractPayment> Match(IEnumerable<JournalEntry> journal, IReadOnlySet<long> ownCharacterIds)
    {
        ArgumentNullException.ThrowIfNull(journal);

        return journal
            .Where(entry => IsReceipt(entry, ownCharacterIds))
            .GroupBy(entry => entry.ContextId!.Value)
            .ToDictionary(group => group.Key, Single);
    }

    private static ContractPayment Single(IGrouping<long, JournalEntry> receipts)
    {
        var distinct = receipts.DistinctBy(entry => (entry.OwnerCharacterId, entry.Id)).ToList();

        return distinct.Count == 1
            ? new ContractPayment(receipts.Key, distinct[0], IsConflict: false)
            : new ContractPayment(receipts.Key, null, IsConflict: true);
    }
}
