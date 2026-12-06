using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.App.ViewModels.Industry;

/// <summary>One current structure profile in the list.</summary>
public sealed class StructureProfileRowViewModel(StructureProfile profile, string facility, string products)
{
    public StructureProfile Profile { get; } = profile;

    public string Name { get; } = profile.Name;

    public string Facility { get; } = facility;

    public string Factor { get; } = profile.MaterialFactor is { } factor ? UiText.Factor(factor) : UiText.Unknown;

    public string Products { get; } = products;

    public string ValidFrom { get; } = UiText.Date(profile.ValidFrom);

    public string Details { get; } = string.Join(" · ", new[] { profile.Details.System, profile.Details.StructureType, profile.Details.Rigs, profile.Details.Note }.Where(text => text.Length > 0));
}
