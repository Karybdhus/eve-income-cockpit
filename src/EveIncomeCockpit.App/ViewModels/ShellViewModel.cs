using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.App.ViewModels.Review;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// The window frame: sidebar navigation, current page, theme, sidebar style and per-monitor zoom.
/// </summary>
public sealed partial class ShellViewModel : ViewModelBase
{
    private readonly UserPreferences _preferences;
    private readonly ShellCallbacks _callbacks;

    [ObservableProperty]
    private ViewModelBase _currentPage;

    [ObservableProperty]
    private double _zoom = 1.0;

    [ObservableProperty]
    private ScreenInfo _currentScreen = ScreenInfo.Unknown;

    /// <summary>Shown above every page: a downloaded or a just installed update.</summary>
    [ObservableProperty]
    private UpdateNoticeViewModel _updateNotice = new(() => { });

    /// <summary>Shown above every page when CCP published newer static data for the industry recipes.</summary>
    [ObservableProperty]
    private RecipeUpdateNoticeViewModel _recipeNotice = new((_, _, _) => Task.CompletedTask);

    public ShellViewModel(AppServices services, UserPreferences preferences, ShellCallbacks callbacks)
    {
        ArgumentNullException.ThrowIfNull(callbacks);

        _preferences = preferences;
        _callbacks = callbacks;
        Navigation = NavigationCatalog.Create(services, this);
        _currentPage = Navigation[0].Page;
        Navigation[0].IsSelected = true;
        SyncBar = new SyncBarViewModel(services, DataChanged);
        Review = new ReviewViewModel(services, RefreshPage);
        _callbacks.ApplyTheme(ThemeCatalog.Find(_preferences.ThemeId));
    }

    public string Title { get; } = UiText.AppTitle;

    public IReadOnlyList<NavigationItem> Navigation { get; }

    public SyncBarViewModel SyncBar { get; }

    public ReviewViewModel Review { get; }

    public string ThemeId
    {
        get => _preferences.ThemeId;
        set
        {
            _preferences.ThemeId = value;
            _callbacks.ApplyTheme(ThemeCatalog.Find(value));
            OnPropertyChanged();
        }
    }

    /// <summary>Changing the language rebuilds the shell, because views read their texts when built.</summary>
    public UiLanguage Language
    {
        get => _preferences.Language;
        set
        {
            if (value == _preferences.Language)
            {
                return;
            }

            _preferences.Language = value;
            _callbacks.ChangeLanguage(value);
        }
    }

    public bool SyncOnStart
    {
        get => _preferences.SyncOnStart;
        set
        {
            _preferences.SyncOnStart = value;
            OnPropertyChanged();
        }
    }

    /// <summary>The prime-piece threshold in million ISK, as the settings page edits it.</summary>
    public decimal PrimeThresholdMillions
    {
        get => _preferences.PrimeThreshold / 1_000_000m;
        set
        {
            _preferences.PrimeThreshold = value * 1_000_000m;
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

    public void OpenSettings()
    {
        Navigate(Navigation[^1]);
    }

    [RelayCommand]
    private void OpenSync()
    {
        Navigate(Navigation[^3]);
    }

    // After a sync: new payments may need review, and the visible page shows new numbers.
    private void DataChanged()
    {
        Review.Reload();
        RefreshPage();
    }

    private void RefreshPage()
    {
        if (CurrentPage is IRefreshOnShow page)
        {
            page.Refresh();
        }
    }

    [RelayCommand]
    private void Navigate(NavigationItem item)
    {
        foreach (var entry in Navigation)
        {
            entry.IsSelected = entry == item;
        }

        CurrentPage = item.Page;

        if (item.Page is IRefreshOnShow page)
        {
            page.Refresh();
        }
    }

    private void ApplyZoom()
    {
        var profile = DisplayProfileCatalog.Find(DisplayProfileId)
            ?? DisplayProfileCatalog.Closest(CurrentScreen.PhysicalWidth, CurrentScreen.PhysicalHeight);

        Zoom = ZoomCalculator.ZoomFor(profile, CurrentScreen.SystemScaling);
    }
}
