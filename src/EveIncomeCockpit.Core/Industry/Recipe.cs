namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// What one run of a blueprint activity consumes and produces, before material efficiency and structure bonuses.
/// </summary>
public sealed record Recipe(int BlueprintTypeId, IndustryActivity Activity, IReadOnlyList<RecipeLine> Products, IReadOnlyList<RecipeLine> Materials);

/// <summary>One item type and its quantity per run.</summary>
public sealed record RecipeLine(int TypeId, long Quantity);
