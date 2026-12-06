using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.App.Industry;

/// <summary>One job for the job list. <see cref="UnitCost"/> is set once the delivered output has a known cost.</summary>
public sealed record IndustryJobRow(
    IndustryJob Job, string Character, string Product, string Facility, decimal? Fees, decimal? UnitCost, JobCostState CostState);

/// <summary>One blueprint of a character's library.</summary>
public sealed record BlueprintRow(OwnedBlueprint Blueprint, string Name, string Character);

/// <summary>A product's market result with its name.</summary>
public sealed record ProductRow(ProductResult Result, string Name);

/// <summary>A facility seen in jobs, for choosing a structure profile's facility.</summary>
public sealed record FacilityChoice(long FacilityId, string Name);
