using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Buyback;

namespace EveIncomeCockpit.App.ViewModels.Buyback;

/// <summary>One group in the picker. A group is either allowed, blocked or neither, never both.</summary>
public sealed partial class GroupChoiceViewModel(BuybackGroup group, bool allowed, bool blocked) : ObservableObject
{
    [ObservableProperty]
    private bool _allowed = allowed;

    [ObservableProperty]
    private bool _blocked = blocked && !allowed;

    public int GroupId { get; } = group.GroupId;

    public string Name { get; } = group.Name;

    partial void OnAllowedChanged(bool value)
    {
        if (value)
        {
            Blocked = false;
        }
    }

    partial void OnBlockedChanged(bool value)
    {
        if (value)
        {
            Allowed = false;
        }
    }
}
