namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// Why a job's output cost is or is not known, so the user sees what is missing (for example a structure profile).
/// </summary>
public enum JobCostState
{
    Known,
    NotProduction,
    NoRecipe,
    UnknownEfficiency,
    ConflictingStructureProfiles,
    BlueprintPriceOpen,
    UnknownFees,
}

/// <summary>Tells the first missing piece of a job's costing.</summary>
public static class JobCosting
{
    public static JobCostState StateOf(IndustryJob job, JobFacts facts)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(facts);

        return true switch
        {
            _ when !IndustryJobLots.IsProduction(job) => JobCostState.NotProduction,
            _ when facts.Recipe is null => JobCostState.NoRecipe,
            _ when job.Activity == IndustryActivity.Manufacturing && facts.MaterialEfficiency is null => JobCostState.UnknownEfficiency,
            _ when facts.StructureFactor is null => JobCostState.ConflictingStructureProfiles,
            _ when facts.BlueprintCostOpen => JobCostState.BlueprintPriceOpen,
            _ when facts.Fees is null => JobCostState.UnknownFees,
            _ => JobCostState.Known,
        };
    }
}
