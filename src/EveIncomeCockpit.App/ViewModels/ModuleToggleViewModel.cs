using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// One module of one character: selected or not, and whether the app already has a data source for it.
/// Selecting is local; scopes are only requested later through "grant permissions".
/// Modules without a source cannot be selected, so no scope is requested before it is used.
/// </summary>
public sealed class ModuleToggleViewModel(string characterId, DataModule module, bool isSelected, bool isAvailable)
{
    public string CharacterId { get; } = characterId;

    public DataModule Module { get; } = module;

    public string Label { get; } = isAvailable || isSelected
        ? UiText.ModuleName(module)
        : $"{UiText.ModuleName(module)} {UiText.ModuleComingLater}";

    public bool IsSelected { get; } = isSelected;

    /// <summary>Deselecting is always possible; selecting only once the module exists.</summary>
    public bool CanToggle { get; } = isSelected || isAvailable;
}
