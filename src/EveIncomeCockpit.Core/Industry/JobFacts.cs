namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// What is known about one job beyond ESI's job record: its recipe, the blueprint's ME, the facility's material
/// factor and the fees paid for it. Null means unknown. <see cref="BlueprintCostOpen"/> marks a job on a bought copy
/// whose price per run is not known yet, so its output cost stays unknown.
/// </summary>
public sealed record JobFacts(Recipe? Recipe, int? MaterialEfficiency, decimal? StructureFactor, decimal? Fees, string Pool)
{
    public bool BlueprintCostOpen { get; init; }

    /// <summary>The structure had no profile, so its factor is that of the structure without rigs.</summary>
    public bool DefaultStructure { get; init; }
}
