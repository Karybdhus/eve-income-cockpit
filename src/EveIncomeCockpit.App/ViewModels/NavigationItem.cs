using CommunityToolkit.Mvvm.ComponentModel;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// One entry in the sidebar. The page is created on first use.
/// </summary>
public sealed partial class NavigationItem(string label, string glyph, Func<ViewModelBase> createPage) : ObservableObject
{
    private ViewModelBase? _page;

    [ObservableProperty]
    private bool _isSelected;

    public string Label { get; } = label;

    /// <summary>Short symbol shown when the sidebar is collapsed to icons.</summary>
    public string Glyph { get; } = glyph;

    public ViewModelBase Page => _page ??= createPage();
}
