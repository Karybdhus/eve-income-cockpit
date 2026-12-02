namespace EveIncomeCockpit.Core.Wallet;

/// <summary>
/// The category of a journal entry and how well it is backed.
/// </summary>
public sealed record JournalClassification(JournalCategory Category, EvidenceQuality Quality)
{
    public static JournalClassification Measured(JournalCategory category)
    {
        return new JournalClassification(category, EvidenceQuality.Measured);
    }

    public static JournalClassification Unknown(JournalCategory category)
    {
        return new JournalClassification(category, EvidenceQuality.Unknown);
    }

    public static JournalClassification Partial(JournalCategory category)
    {
        return new JournalClassification(category, EvidenceQuality.Partial);
    }
}
