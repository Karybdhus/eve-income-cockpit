using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// The income the wallet journal can prove: ratting (paid bounties and realised ESS, minus the bounty taxes
/// booked as their own entries), miscellaneous rewards (freelance jobs with their tax), and payments the user
/// assigned as income. Market sales are not income here: only the margin counts, which needs the trading module.
/// A user's assignment always wins over the automatic classification.
/// </summary>
public static class WalletIncome
{
    private static readonly Dictionary<JournalCategory, IncomeCategory> MeasuredIncome = new()
    {
        [JournalCategory.RattingBounty] = IncomeCategory.Ratting,
        [JournalCategory.EssRealized] = IncomeCategory.Ratting,
        [JournalCategory.RattingTax] = IncomeCategory.Ratting,
        [JournalCategory.FreelanceReward] = IncomeCategory.Misc,
        [JournalCategory.FreelanceTax] = IncomeCategory.Misc,
    };

    /// <summary>Which category an entry counts towards, if it is measured income at all.</summary>
    public static IncomeCategory? CategoryOf(JournalClassification classification, ManualAssignment? assignment = null)
    {
        ArgumentNullException.ThrowIfNull(classification);

        if (assignment is not null)
        {
            return assignment.CountsAsIncome ? assignment.Category : null;
        }

        return classification.Quality == EvidenceQuality.Measured
            && MeasuredIncome.TryGetValue(classification.Category, out var category)
                ? category
                : null;
    }

    /// <summary>
    /// Sums a period. Without any journal entry every category stays unknown instead of becoming 0.
    /// </summary>
    public static IncomeSummary Summarize(
        IReadOnlyList<(JournalEntry Entry, JournalClassification Classification)> period,
        Func<JournalEntry, ManualAssignment?>? assignmentOf = null)
    {
        ArgumentNullException.ThrowIfNull(period);

        if (period.Count == 0)
        {
            return new IncomeSummary(new Dictionary<IncomeCategory, decimal>(), 0m);
        }

        var known = MeasuredIncome.Values.Distinct().ToDictionary(category => category, _ => 0m);
        var unassigned = 0m;

        foreach (var (entry, classification) in period)
        {
            var assignment = assignmentOf?.Invoke(entry);

            if (CategoryOf(classification, assignment) is { } category)
            {
                known[category] = known.GetValueOrDefault(category) + (entry.Amount ?? 0m);
            }
            else if (IsUnassigned(entry, classification, assignment))
            {
                unassigned += entry.Amount!.Value;
            }
        }

        return new IncomeSummary(known, unassigned);
    }

    /// <summary>Incoming money without enough evidence to count as income and without a user decision.</summary>
    public static bool IsUnassigned(JournalEntry entry, JournalClassification classification, ManualAssignment? assignment = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(classification);

        return assignment is null && classification.Quality == EvidenceQuality.Unknown && entry.Amount > 0m;
    }

    /// <summary>The unassigned money grouped by journal type, largest first, so its origin is visible.</summary>
    public static IReadOnlyList<UnassignedGroup> UnassignedByType(
        IReadOnlyList<(JournalEntry Entry, JournalClassification Classification)> period,
        Func<JournalEntry, ManualAssignment?>? assignmentOf = null)
    {
        ArgumentNullException.ThrowIfNull(period);

        return period
            .Where(item => IsUnassigned(item.Entry, item.Classification, assignmentOf?.Invoke(item.Entry)))
            .GroupBy(item => item.Entry.RefType, StringComparer.Ordinal)
            .Select(group => new UnassignedGroup(group.Key, group.Count(), group.Sum(item => item.Entry.Amount!.Value)))
            .OrderByDescending(group => group.Total)
            .ToList();
    }
}
