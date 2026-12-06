using System.Globalization;

using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// A cancelled manufacturing or reaction job keeps its materials and delivers nothing, so their cost is an industry
/// loss on the day of the cancellation. Materials that were not bought cost nothing, as in every industry cost. When
/// the job's consumption could not be computed or a material has no price, the loss is unknown and counted apart.
/// </summary>
public sealed record CancelledJobLoss(decimal Amount, int Unknown)
{
    public static CancelledJobLoss Of(
        IEnumerable<IndustryJob> jobs,
        IReadOnlyCollection<Disposal> consumption,
        IReadOnlyDictionary<string, DisposalCover> coverById,
        ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        ArgumentNullException.ThrowIfNull(consumption);
        ArgumentNullException.ThrowIfNull(coverById);
        ArgumentNullException.ThrowIfNull(period);

        var amount = 0m;
        var unknown = 0;

        foreach (var job in jobs.Where(job => IsCancelledProduction(job) && period.Contains(CancelledAt(job))))
        {
            if (MaterialCost(job, consumption, coverById) is { } cost)
            {
                amount -= cost;
            }
            else
            {
                unknown++;
            }
        }

        return new CancelledJobLoss(amount, unknown);
    }

    public static bool IsCancelledProduction(IndustryJob job)
    {
        ArgumentNullException.ThrowIfNull(job);

        return IndustryJobLots.IsProduction(job) && job.Status == IndustryJobStatus.Cancelled;
    }

    // ESI sets the completed date when a job is cancelled; the planned end is the fallback.
    private static DateTimeOffset CancelledAt(IndustryJob job)
    {
        return job.Schedule.Completed ?? job.Schedule.End;
    }

    private static decimal? MaterialCost(IndustryJob job, IReadOnlyCollection<Disposal> consumption, IReadOnlyDictionary<string, DisposalCover> coverById)
    {
        var prefix = string.Create(CultureInfo.InvariantCulture, $"job:{job.JobId}:in:");
        var inputIds = consumption.Select(input => input.SaleId).Where(id => id.StartsWith(prefix, StringComparison.Ordinal)).ToList();

        return inputIds.Count == 0 ? null : new ProductionCost(inputIds, 0m).Total(coverById);
    }
}
