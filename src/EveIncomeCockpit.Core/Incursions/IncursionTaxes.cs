using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Incursions;

/// <summary>
/// Pairs corporate reward taxes with incursion payouts. CCP books the tax as its own entry at the time of the payout
/// without naming it; a tax belongs to the incursion payout of the same character closest in time within
/// <see cref="Window"/>. A tax without such a payout belongs to another corporate reward and keeps its classification.
/// </summary>
public static class IncursionTaxes
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    /// <summary>The tax entries of incursion payouts, by the payout they belong to.</summary>
    public static IReadOnlyDictionary<JournalEntry, IReadOnlyList<JournalEntry>> ByPayout(IEnumerable<JournalEntry> journal)
    {
        ArgumentNullException.ThrowIfNull(journal);

        var entries = journal.ToList();
        var payouts = entries.Where(IncursionRewards.IsPayout).ToList();
        var taxes = new Dictionary<JournalEntry, IReadOnlyList<JournalEntry>>();

        foreach (var tax in entries.Where(IncursionRewards.IsTax))
        {
            if (ClosestPayout(tax, payouts) is { } payout)
            {
                taxes[payout] = [.. taxes.GetValueOrDefault(payout) ?? [], tax];
            }
        }

        return taxes;
    }

    /// <summary>The (character, ref id) of every tax entry that belongs to an incursion payout.</summary>
    public static IReadOnlySet<(long CharacterId, long RefId)> Paired(IEnumerable<JournalEntry> journal)
    {
        return ByPayout(journal).Values.SelectMany(taxes => taxes).Select(tax => (tax.OwnerCharacterId, tax.Id)).ToHashSet();
    }

    private static JournalEntry? ClosestPayout(JournalEntry tax, List<JournalEntry> payouts)
    {
        return payouts
            .Where(payout => payout.OwnerCharacterId == tax.OwnerCharacterId && (payout.Date - tax.Date).Duration() <= Window)
            .OrderBy(payout => (payout.Date - tax.Date).Duration())
            .ThenBy(payout => payout.Id)
            .FirstOrDefault();
    }
}
