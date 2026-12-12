using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Finds the sales tax of each market sale. ESI gives the tax entry no reference, but CCP books it as the very
/// next journal entry of the same character, in the same second or, when the clock ticks over, the one after
/// (seen in real data). Journal ids are shared by all of EVE, so other characters' entries may lie in between: the
/// next entry is the next higher id of this character, not id + 1. Only that binding counts, and only for a tax
/// that fits the sale (at most a tenth of it); a tax found by nearness alone stays unlinked, and an unlinked tax is
/// never taken as 0.
/// </summary>
public static class SalesTaxLinks
{
    private static readonly TimeSpan BookingDelay = TimeSpan.FromSeconds(1);

    // Sales tax in EVE stays far below this share of the sale, whatever the skills and standings.
    private const decimal MaxTaxShare = 0.1m;

    /// <summary>The tax entry for each sale entry, keyed by owner and sale journal id.</summary>
    public static IReadOnlyDictionary<(long Owner, long SaleEntryId), JournalEntry> Link(IEnumerable<JournalEntry> journal)
    {
        ArgumentNullException.ThrowIfNull(journal);

        var links = new Dictionary<(long, long), JournalEntry>();

        foreach (var entries in journal.GroupBy(entry => entry.OwnerCharacterId))
        {
            LinkCharacter(entries.OrderBy(entry => entry.Id).ToList(), links);
        }

        return links;
    }

    private static void LinkCharacter(List<JournalEntry> ordered, Dictionary<(long, long), JournalEntry> links)
    {
        for (var index = 0; index < ordered.Count - 1; index++)
        {
            var sale = ordered[index];
            var next = ordered[index + 1];

            if (IsSale(sale) && IsTax(next) && BelongTogether(sale, next))
            {
                links[(sale.OwnerCharacterId, sale.Id)] = next;
            }
        }
    }

    private static bool BelongTogether(JournalEntry sale, JournalEntry tax)
    {
        var delay = tax.Date - sale.Date;

        return delay >= TimeSpan.Zero && delay <= BookingDelay && -tax.Amount <= sale.Amount * MaxTaxShare;
    }

    private static bool IsSale(JournalEntry entry)
    {
        return entry.RefType == "market_transaction" && entry.Amount > 0m;
    }

    private static bool IsTax(JournalEntry entry)
    {
        return entry.RefType == "transaction_tax" && entry.Amount < 0m;
    }
}
