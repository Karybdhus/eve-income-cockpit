using EveIncomeCockpit.App.Industry;

namespace EveIncomeCockpit.App.ViewModels.Industry;

/// <summary>One blueprint in the library.</summary>
public sealed class BlueprintRowViewModel(BlueprintRow row)
{
    public string Name { get; } = row.Name;

    public string Character { get; } = row.Character;

    public string Kind { get; } = row.Blueprint.IsCopy ? UiText.BlueprintCopyShort : UiText.BlueprintOriginalShort;

    public string MaterialEfficiency { get; } = UiText.Quantity(row.Blueprint.MaterialEfficiency);

    public int MaterialEfficiencySort { get; } = row.Blueprint.MaterialEfficiency;

    public string TimeEfficiency { get; } = UiText.Quantity(row.Blueprint.TimeEfficiency);

    public int TimeEfficiencySort { get; } = row.Blueprint.TimeEfficiency;

    public string Runs { get; } = row.Blueprint.RemainingRuns is { } runs ? UiText.Quantity(runs) : UiText.Unlimited;

    public int RunsSort { get; } = row.Blueprint.RemainingRuns ?? int.MaxValue;

    public string NpcValue { get; } = row.NpcValue is { } value ? UiText.TableIsk(value) : "";

    public decimal NpcValueSort { get; } = row.NpcValue ?? -1m;
}
