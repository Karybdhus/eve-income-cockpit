using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.Infrastructure.Sync;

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

    /// <summary>The data this page shows, for the header's page sync; null where only a full sync fits.</summary>
    public SyncScope? SyncScope { get; init; }

    /// <summary>The label of the page sync button, when the page's data has a name of its own (the wallet).</summary>
    public string SyncLabel { get; init; } = UiText.SyncThisPage;
}
