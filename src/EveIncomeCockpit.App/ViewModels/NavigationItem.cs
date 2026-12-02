using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// One entry in the sidebar. The page is created on first use.
/// </summary>
public sealed partial class NavigationItem(string label, Geometry icon, Func<ViewModelBase> createPage) : ObservableObject
{
    private ViewModelBase? _page;

    [ObservableProperty]
    private bool _isSelected;

    public string Label { get; } = label;

    /// <summary>Line icon; the only thing shown when the sidebar is collapsed.</summary>
    public Geometry Icon { get; } = icon;

    public ViewModelBase Page => _page ??= createPage();
}
