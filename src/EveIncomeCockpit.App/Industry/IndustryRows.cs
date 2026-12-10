using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.App.Industry;

/// <summary>One job for the job list. <see cref="UnitCost"/> is set once the delivered output has a known cost.</summary>
public sealed record IndustryJobRow(
    IndustryJob Job, string Character, string Product, string Facility, decimal? Fees, decimal? UnitCost, JobCostState CostState)
{
    /// <summary>The cost assumes the structure without rigs because no profile covers it.</summary>
    public bool DefaultStructure { get; init; }
}

/// <summary>One blueprint of a character's library.</summary>
public sealed record BlueprintRow(OwnedBlueprint Blueprint, string Name, string Character)
{
    /// <summary>What an NPC seeds the original for; null for copies and for originals no NPC sells.</summary>
    public decimal? NpcValue { get; init; }
}

/// <summary>A product's market result with its name.</summary>
public sealed record ProductRow(ProductResult Result, string Name);

/// <summary>A facility seen in jobs, for choosing a structure profile's facility; player structures a character could read carry their setup.</summary>
public sealed record FacilityChoice(long FacilityId, string Name)
{
    public FacilitySetup? Setup { get; init; }
}

/// <summary>Type and system of a player structure; the type or the security of the system may still be unknown.</summary>
public sealed record FacilitySetup(int? TypeId, string TypeName, string SystemName, decimal? Security);
