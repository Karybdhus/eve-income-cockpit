using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// One module of one character: selected or not, and which pages its data feeds.
/// Selecting is local; scopes are only requested later through "grant permissions".
/// </summary>
public sealed class ModuleToggleViewModel(string characterId, DataModule module, bool isSelected)
{
    public string CharacterId { get; } = characterId;

    public DataModule Module { get; } = module;

    public string Label { get; } = UiText.ModuleName(module);

    public string Usage { get; } = UiText.ModuleUsage(module);

    public bool IsSelected { get; } = isSelected;
}
