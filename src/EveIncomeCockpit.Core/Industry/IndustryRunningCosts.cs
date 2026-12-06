using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// Industry fees that belong to no output: research, copying, invention, cancelled jobs and jobs older than the job archive. They are
/// deducted on the day they were paid. Fees of known manufacturing and reaction jobs with output are part of its cost.
/// </summary>
public static class IndustryRunningCosts
{
    public const string JobContext = "industry_job_id";

    /// <summary>The running industry fees among the entries, as a negative amount.</summary>
    public static decimal Of(IEnumerable<(JournalEntry Entry, JournalClassification Classification)> entries, IReadOnlySet<long> productionJobIds)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(productionJobIds);

        return entries
            .Where(item => item.Classification.Category == JournalCategory.IndustryFee && !IsProductionFee(item.Entry, productionJobIds))
            .Sum(item => item.Entry.Amount ?? 0m);
    }

    private static bool IsProductionFee(JournalEntry entry, IReadOnlySet<long> productionJobIds)
    {
        return entry.ContextIdType == JobContext && entry.ContextId is { } jobId && productionJobIds.Contains(jobId);
    }
}
