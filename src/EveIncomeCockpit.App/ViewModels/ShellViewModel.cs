using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// The window frame: sidebar navigation, current page, theme, sidebar style and per-monitor zoom.
/// </summary>
public sealed partial class ShellViewModel : ViewModelBase
{
    private readonly UserPreferences _preferences;
    private readonly Action<ThemePalette> _applyTheme;

    [ObservableProperty]
    private ViewModelBase _currentPage;

    [ObservableProperty]
    private double _zoom = 1.0;

    [ObservableProperty]
    private ScreenInfo _currentScreen = ScreenInfo.Unknown;

    public ShellViewModel(AppServices services, UserPreferences preferences, Action<ThemePalette> applyTheme)
    {
        _preferences = preferences;
        _applyTheme = applyTheme;
        Navigation = NavigationCatalog.Create(services, this);
        _currentPage = Navigation[0].Page;
        Navigation[0].IsSelected = true;
        _applyTheme(ThemeCatalog.Find(_preferences.ThemeId));
    }

    public string Title { get; } = UiText.AppTitle;

    public IReadOnlyList<NavigationItem> Navigation { get; }

    public string ThemeId
    {
        get => _preferences.ThemeId;
        set
        {
            _preferences.ThemeId = value;
            _applyTheme(ThemeCatalog.Find(value));
            OnPropertyChanged();
        }
    }

    public bool CompactSidebar
    {
        get => _preferences.CompactSidebar;
        set
        {
            _preferences.CompactSidebar = value;
            OnPropertyChanged();
        }
    }

    /// <summary>The resolution profile chosen for the current monitor, or automatic detection.</summary>
    public string DisplayProfileId
    {
        get => _preferences.DisplayProfileFor(CurrentScreen.Key);
        set
        {
            _preferences.SetDisplayProfile(CurrentScreen.Key, value);
            ApplyZoom();
            OnPropertyChanged();
        }
    }

    /// <summary>Called by the window when it opens or moves to another monitor.</summary>
    public void UseScreen(ScreenInfo screen)
    {
        if (screen == CurrentScreen)
        {
            return;
        }

        CurrentScreen = screen;
        ApplyZoom();
        OnPropertyChanged(nameof(DisplayProfileId));
    }

    [RelayCommand]
    private void Navigate(NavigationItem item)
    {
        foreach (var entry in Navigation)
        {
            entry.IsSelected = entry == item;
        }

        CurrentPage = item.Page;
    }

    private void ApplyZoom()
    {
        var profile = DisplayProfileCatalog.Find(DisplayProfileId)
            ?? DisplayProfileCatalog.Closest(CurrentScreen.PhysicalWidth, CurrentScreen.PhysicalHeight);

        Zoom = ZoomCalculator.ZoomFor(profile, CurrentScreen.SystemScaling);
    }
}
