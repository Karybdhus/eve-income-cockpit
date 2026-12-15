using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Incursions;

/// <summary>
/// Classifies CONCORD's incursion payouts and the corporation tax booked against them. Only a receipt is a payout and
/// only a payment is a tax; anything else stays unvalidated.
/// </summary>
public static class IncursionRewards
{
    public const string PayoutRefType = "corporate_reward_payout";
    public const string TaxRefType = "corporate_reward_tax";

    public static JournalClassification? Classify(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return entry.RefType switch
        {
            PayoutRefType => entry.Amount > 0m
                ? JournalClassification.Measured(JournalCategory.IncursionPayout)
                : JournalClassification.Unknown(JournalCategory.RewardUnvalidated),
            TaxRefType => entry.Amount < 0m
                ? JournalClassification.Measured(JournalCategory.IncursionTax)
                : JournalClassification.Unknown(JournalCategory.RewardUnvalidated),
            _ => null,
        };
    }
}
