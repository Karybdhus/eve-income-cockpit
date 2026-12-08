using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Buyback;

namespace EveIncomeCockpit.App.ViewModels.Buyback;

/// <summary>
/// The card that slides in to allow or block item groups. Changes stay in the card until the user applies them.
/// </summary>
public sealed partial class GroupPickerViewModel : ObservableObject
{
    private readonly Action<IReadOnlySet<int>, IReadOnlySet<int>> _apply;
    private List<GroupChoiceViewModel> _all = [];

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private string _search = "";

    [ObservableProperty]
    private IReadOnlyList<GroupChoiceViewModel> _visible = [];

    public GroupPickerViewModel(Action<IReadOnlySet<int>, IReadOnlySet<int>> apply)
    {
        _apply = apply;
    }

    public bool HasNoGroups => _all.Count == 0;

    public void Open(IReadOnlyList<BuybackGroup> groups, IReadOnlySet<int> allowed, IReadOnlySet<int> blocked)
    {
        ArgumentNullException.ThrowIfNull(groups);

        _all = groups.Select(group => new GroupChoiceViewModel(group, allowed.Contains(group.GroupId), blocked.Contains(group.GroupId))).ToList();
        Search = "";
        Filter();
        OnPropertyChanged(nameof(HasNoGroups));
        IsOpen = true;
    }

    partial void OnSearchChanged(string value)
    {
        Filter();
    }

    [RelayCommand]
    private void Apply()
    {
        _apply(_all.Where(choice => choice.Allowed).Select(choice => choice.GroupId).ToHashSet(),
            _all.Where(choice => choice.Blocked).Select(choice => choice.GroupId).ToHashSet());
        IsOpen = false;
    }

    [RelayCommand]
    private void Close()
    {
        IsOpen = false;
    }

    // Chosen groups stay on top, so a long list never hides what is already set.
    private void Filter()
    {
        var text = Search.Trim();

        Visible = _all.Where(choice => text.Length == 0 || choice.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase))
            .OrderByDescending(choice => choice.Allowed || choice.Blocked)
            .ToList();
    }
}
