using CommunityToolkit.Mvvm.ComponentModel;

namespace EveIncomeCockpit.App.ViewModels.Assets;

/// <summary>
/// One character checkbox of the wealth page; unticked characters leave every total, chart and list.
/// </summary>
public sealed partial class CharacterToggleViewModel(string characterId, string name, Action changed) : ObservableObject
{
    [ObservableProperty]
    private bool _isSelected = true;

    public string CharacterId { get; } = characterId;

    public string Name { get; } = name;

    partial void OnIsSelectedChanged(bool value)
    {
        changed();
    }
}
