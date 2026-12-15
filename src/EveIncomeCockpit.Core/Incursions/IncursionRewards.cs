using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Incursions;

/// <summary>
/// Recognises CONCORD's incursion payouts. A corporate reward also pays player corporation projects, SRP or freelance
/// work, so only a payout CONCORD sends counts; any other keeps the NPC reward rules. A corporate reward tax names no
/// payout: it counts as incursion tax only when <see cref="IncursionTaxes"/> pairs it with an incursion payout.
/// The CONCORD sender (first party) is the researched rule of 2026-12-15; confirm it with the first real payout.
/// </summary>
public static class IncursionRewards
{
    public const long Concord = 1000125;
    public const string PayoutRefType = "corporate_reward_payout";
    public const string TaxRefType = "corporate_reward_tax";

    public static JournalClassification? Classify(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (!IsFromConcord(entry))
        {
            return null;
        }

        return entry.Amount > 0m
            ? JournalClassification.Measured(JournalCategory.IncursionPayout)
            : JournalClassification.Unknown(JournalCategory.RewardUnvalidated);
    }

    public static bool IsPayout(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return IsFromConcord(entry) && entry.Amount > 0m;
    }

    public static bool IsTax(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return entry.RefType == TaxRefType && entry.Amount < 0m;
    }

    private static bool IsFromConcord(JournalEntry entry)
    {
        return entry.RefType == PayoutRefType && entry.FirstPartyId == Concord;
    }
}
