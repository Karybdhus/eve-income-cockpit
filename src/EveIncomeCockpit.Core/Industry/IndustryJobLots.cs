using System.Globalization;

using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// Turns manufacturing and reaction jobs into FIFO steps. A started job consumes its materials at the start from the
/// installer's pool; a delivered job adds its output as an industry lot priced by those materials and its fees. A job
/// whose consumption cannot be computed exactly (no recipe, unknown ME or factor) consumes nothing and delivers a lot
/// of unknown cost. A cancelled job keeps its materials and delivers nothing; a reverted job neither consumes nor delivers.
/// </summary>
public static class IndustryJobLots
{
    private static readonly HashSet<IndustryJobStatus> Started =
        [IndustryJobStatus.Active, IndustryJobStatus.Paused, IndustryJobStatus.Ready, IndustryJobStatus.Delivered, IndustryJobStatus.Cancelled];

    public static bool IsProduction(IndustryJob job)
    {
        ArgumentNullException.ThrowIfNull(job);

        return job.Activity is IndustryActivity.Manufacturing or IndustryActivity.Reaction;
    }

    public static IReadOnlyList<Disposal> Consumption(IndustryJob job, JobFacts facts)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(facts);

        if (!IsProduction(job) || !Started.Contains(job.Status) || facts.Recipe is not { } recipe
            || EfficiencyOf(job, facts) is not { } me || facts.StructureFactor is not { } factor)
        {
            return [];
        }

        return recipe.Materials
            .Select(material => new Disposal(InputId(job, material.TypeId), material.TypeId, MaterialNeed.Of(material.Quantity, job.Runs, me, factor), job.Schedule.Start)
            {
                Pool = facts.Pool,
                Seller = job.InstallerId,
                BoughtFirst = true,
            })
            .ToList();
    }

    public static Acquisition? Output(IndustryJob job, JobFacts facts, IReadOnlyList<Disposal> consumption)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(consumption);

        if (!IsProduction(job) || job.Status != IndustryJobStatus.Delivered || facts.Recipe?.Products is not [var product])
        {
            return null;
        }

        var id = "job:" + job.JobId.ToString(CultureInfo.InvariantCulture);
        var quantity = product.Quantity * (job.SuccessfulRuns ?? job.Runs);
        var delivered = job.Schedule.Completed ?? job.Schedule.End;
        var priced = consumption.Count > 0 && !facts.BlueprintCostOpen;

        return new Acquisition(id, product.TypeId, quantity, null, delivered, LotOrigin.Industry)
        {
            Production = priced ? new ProductionCost(consumption.Select(input => input.SaleId).ToList(), facts.Fees) : null,
        };
    }

    // Reactions have no material efficiency.
    private static int? EfficiencyOf(IndustryJob job, JobFacts facts)
    {
        return job.Activity == IndustryActivity.Reaction ? 0 : facts.MaterialEfficiency;
    }

    private static string InputId(IndustryJob job, int materialTypeId)
    {
        return string.Create(CultureInfo.InvariantCulture, $"job:{job.JobId}:in:{materialTypeId}");
    }
}
