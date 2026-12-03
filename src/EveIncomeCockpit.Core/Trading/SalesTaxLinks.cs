using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Finds the sales tax of each market sale. ESI gives the tax entry no reference, but CCP books it as the very
/// next journal entry of the same character in the same second. Only that exact binding counts; a tax found
/// by nearness alone stays unlinked, and an unlinked tax is never taken as 0.
/// </summary>
public static class SalesTaxLinks
{
    /// <summary>The tax entry for each sale entry, keyed by owner and sale journal id.</summary>
    public static IReadOnlyDictionary<(long Owner, long SaleEntryId), JournalEntry> Link(IEnumerable<JournalEntry> journal)
    {
        ArgumentNullException.ThrowIfNull(journal);

        var entries = journal.ToList();
        var taxes = entries
            .Where(entry => entry.RefType == "transaction_tax" && entry.Amount < 0m)
            .ToDictionary(entry => (entry.OwnerCharacterId, entry.Id));
        var links = new Dictionary<(long, long), JournalEntry>();

        foreach (var sale in entries.Where(entry => entry.RefType == "market_transaction" && entry.Amount > 0m))
        {
            if (taxes.TryGetValue((sale.OwnerCharacterId, sale.Id + 1), out var tax) && tax.Date == sale.Date)
            {
                links[(sale.OwnerCharacterId, sale.Id)] = tax;
            }
        }

        return links;
    }
}
