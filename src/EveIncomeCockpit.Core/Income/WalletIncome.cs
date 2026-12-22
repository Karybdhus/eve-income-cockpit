using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// The income the wallet journal can prove: ratting (paid bounties and realised ESS, minus the bounty taxes
/// booked as their own entries), incursion payouts net of their tax, miscellaneous rewards (freelance jobs, NPC rewards and insurance with their taxes), paid contracts by their
/// contents, and payments the user assigned as income. Market sales are not income here: only the margin counts,
/// which needs the trading module. A user's assignment always wins over every automatic rule.
/// </summary>
public static class WalletIncome
{
    private static readonly Dictionary<JournalCategory, IncomeCategory> MeasuredIncome = new()
    {
        [JournalCategory.RattingBounty] = IncomeCategory.Ratting,
        [JournalCategory.EssRealized] = IncomeCategory.Ratting,
        [JournalCategory.RattingTax] = IncomeCategory.Ratting,
        [JournalCategory.IncursionPayout] = IncomeCategory.Incursions,
        [JournalCategory.IncursionTax] = IncomeCategory.Incursions,
        [JournalCategory.FreelanceReward] = IncomeCategory.Misc,
        [JournalCategory.FreelanceTax] = IncomeCategory.Misc,
        [JournalCategory.NpcReward] = IncomeCategory.Misc,
        [JournalCategory.NpcRewardTax] = IncomeCategory.Misc,
    };

    /// <summary>
    /// How an entry counts: income shares per category, a share without category for unexplained incoming
    /// money, or nothing at all (costs, transfers, assignments that are not income).
    /// </summary>
    public static IReadOnlyList<IncomeShare> SharesOf(
        JournalEntry entry,
        JournalClassification classification,
        ManualAssignment? assignment = null,
        ContractIncome? contract = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(classification);

        var amount = entry.Amount ?? 0m;

        if (assignment is not null)
        {
            return assignment.CountsAsIncome ? [new IncomeShare(assignment.Category, amount)] : [];
        }

        if (classification.Quality == EvidenceQuality.Measured && MeasuredIncome.TryGetValue(classification.Category, out var category))
        {
            return [new IncomeShare(category, amount)];
        }

        if (contract is not null && amount > 0m)
        {
            return contract.Shares;
        }

        return classification.Quality == EvidenceQuality.Unknown && amount > 0m ? [new IncomeShare(null, amount)] : [];
    }

    /// <summary>The category an entry mainly counts towards, if it is income at all.</summary>
    public static IncomeCategory? CategoryOf(IReadOnlyList<IncomeShare> shares)
    {
        ArgumentNullException.ThrowIfNull(shares);

        return shares.Where(share => share.Category is not null).OrderByDescending(share => share.Amount).FirstOrDefault()?.Category;
    }

    /// <summary>Incoming money, or part of it, without enough evidence to count as income and without a user decision.</summary>
    public static bool IsUnassigned(IReadOnlyList<IncomeShare> shares)
    {
        ArgumentNullException.ThrowIfNull(shares);

        return shares.Any(share => share.Category is null);
    }

    /// <summary>
    /// Sums a period. Only categories with an entry become known; the report decides whether the journal covers the
    /// whole period, so that a category without an entry was 0 and not unread.
    /// </summary>
    public static IncomeSummary Summarize(IReadOnlyList<(JournalEntry Entry, IReadOnlyList<IncomeShare> Shares)> period)
    {
        ArgumentNullException.ThrowIfNull(period);

        if (period.Count == 0)
        {
            return new IncomeSummary(new Dictionary<IncomeCategory, decimal>(), 0m);
        }

        var known = new Dictionary<IncomeCategory, decimal>();
        var unassigned = 0m;

        foreach (var share in period.SelectMany(item => item.Shares))
        {
            if (share.Category is { } category)
            {
                known[category] = known.GetValueOrDefault(category) + share.Amount;
            }
            else
            {
                unassigned += share.Amount;
            }
        }

        return new IncomeSummary(known, unassigned);
    }

    /// <summary>The unassigned money grouped by journal type, largest first, so its origin is visible.</summary>
    public static IReadOnlyList<UnassignedGroup> UnassignedByType(IReadOnlyList<(JournalEntry Entry, IReadOnlyList<IncomeShare> Shares)> period)
    {
        ArgumentNullException.ThrowIfNull(period);

        return period
            .Select(item => (item.Entry.RefType, Open: item.Shares.Where(share => share.Category is null).Sum(share => share.Amount)))
            .Where(item => item.Open > 0m)
            .GroupBy(item => item.RefType, StringComparer.Ordinal)
            .Select(group => new UnassignedGroup(group.Key, group.Count(), group.Sum(item => item.Open)))
            .OrderByDescending(group => group.Total)
            .ToList();
    }
}
