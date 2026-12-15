using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Incursions;

/// <summary>
/// The incursion payouts of a journal with the tax booked against each; without a tax entry the corporation took none.
/// </summary>
public static class IncursionPayouts
{
    public static IReadOnlyList<IncursionPayout> Of(IEnumerable<JournalEntry> journal)
    {
        ArgumentNullException.ThrowIfNull(journal);

        var entries = journal.ToList();
        var taxes = IncursionTaxes.ByPayout(entries);

        return entries
            .Where(IncursionRewards.IsPayout)
            .Select(payout => new IncursionPayout(payout.Date, payout.OwnerCharacterId, payout.Amount!.Value,
                taxes.GetValueOrDefault(payout)?.Sum(tax => tax.Amount!.Value) ?? 0m))
            .OrderBy(payout => payout.At)
            .ThenBy(payout => payout.CharacterId)
            .ToList();
    }
}
