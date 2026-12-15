using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Incursions;

/// <summary>
/// Pairs measured incursion payouts with their corporation tax. CCP books the tax as its own entry at the time of the
/// payout; a tax belongs to the payout of the same character closest in time within <see cref="TaxWindow"/>. Without
/// a tax entry the corporation took none.
/// </summary>
public static class IncursionPayouts
{
    public static readonly TimeSpan TaxWindow = TimeSpan.FromMinutes(1);

    public static IReadOnlyList<IncursionPayout> Of(IEnumerable<(JournalEntry Entry, JournalClassification Classification)> journal)
    {
        ArgumentNullException.ThrowIfNull(journal);

        var measured = journal
            .Where(item => item.Classification.Quality == EvidenceQuality.Measured && item.Entry.Amount is not null)
            .ToList();
        var payouts = measured.Where(item => item.Classification.Category == JournalCategory.IncursionPayout).Select(item => item.Entry).ToList();
        var taxes = measured.Where(item => item.Classification.Category == JournalCategory.IncursionTax).Select(item => item.Entry).ToList();
        var taxByPayout = new Dictionary<JournalEntry, decimal>();
        var unpaired = new List<JournalEntry>();

        foreach (var tax in taxes)
        {
            if (ClosestPayout(tax, payouts) is { } payout)
            {
                taxByPayout[payout] = taxByPayout.GetValueOrDefault(payout) + tax.Amount!.Value;
            }
            else
            {
                unpaired.Add(tax);
            }
        }

        return payouts
            .Select(payout => new IncursionPayout(payout.Date, payout.OwnerCharacterId, payout.Amount, taxByPayout.GetValueOrDefault(payout)))
            .Concat(unpaired.Select(tax => new IncursionPayout(tax.Date, tax.OwnerCharacterId, null, tax.Amount!.Value)))
            .OrderBy(payout => payout.At)
            .ThenBy(payout => payout.CharacterId)
            .ToList();
    }

    private static JournalEntry? ClosestPayout(JournalEntry tax, IReadOnlyList<JournalEntry> payouts)
    {
        return payouts
            .Where(payout => payout.OwnerCharacterId == tax.OwnerCharacterId && (payout.Date - tax.Date).Duration() <= TaxWindow)
            .OrderBy(payout => (payout.Date - tax.Date).Duration())
            .ThenBy(payout => payout.Id)
            .FirstOrDefault();
    }
}
