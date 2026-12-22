using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Overview;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Updates;
using EveIncomeCockpit.App.ViewModels.Review;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// The window frame: sidebar navigation, current page, theme, sidebar style.
/// </summary>
public sealed partial class ShellViewModel : ViewModelBase
{
    private readonly UserPreferences _preferences;
    private readonly ShellCallbacks _callbacks;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageLoader))]
    private ViewModelBase _currentPage;

    /// <summary>Shown above every page: a downloaded or a just installed update.</summary>
    [ObservableProperty]
    private UpdateNoticeViewModel _updateNotice = new(() => { });

    /// <summary>Shown above every page after an unexpected error, with the way to the error log.</summary>
    [ObservableProperty]
    private ErrorNoticeViewModel _errorNotice = new(() => { });

    public ShellViewModel(AppServices services, UserPreferences preferences, ShellCallbacks callbacks)
    {
        ArgumentNullException.ThrowIfNull(callbacks);

        _preferences = preferences;
        _callbacks = callbacks;
        Navigation = NavigationCatalog.Create(services, this);
        _currentPage = Navigation[0].Page;
        Navigation[0].IsSelected = true;
        SyncBar = new SyncBarViewModel(services, DataChanged);
        SyncBar.ShowPage(Navigation[0].SyncScope, Navigation[0].SyncLabel);
        Review = new ReviewViewModel(services, RefreshPage);
        _callbacks.ApplyTheme(_preferences.ThemeId);
    }

    public string Title { get; } = UiText.AppTitle;

    public string ShortTitle { get; } = UiText.AppShortTitle;

    public Func<Task<UpdateResult>>? UpdateTestBuild => _callbacks.UpdateTestBuild;

    public IReadOnlyList<NavigationItem> Navigation { get; }

    public SyncBarViewModel SyncBar { get; }

    public ReviewViewModel Review { get; }

    public string ThemeId
    {
        get => _preferences.ThemeId;
        set
        {
            _preferences.ThemeId = value;
            _callbacks.ApplyTheme(value);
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

    /// <summary>Takes effect with the next update check, at the next start.</summary>
    public bool BetaUpdates
    {
        get => UpdateChannel.WantsBetas(_preferences.BetaUpdates, AppServices.Version);
        set
        {
            _preferences.BetaUpdates = value;
            OnPropertyChanged();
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

    public void OpenSettings()
    {
        Navigate(Navigation[^1]);
    }

    [RelayCommand]
    private void OpenSync()
    {
        Navigate(Navigation[^3]);
    }

    /// <summary>Opens the page an overview hint leads to.</summary>
    public void Open(HintTarget target)
    {
        if (target == HintTarget.Characters)
        {
            Navigate(Navigation[^2]);
        }
        else if (target == HintTarget.Sync)
        {
            OpenSync();
        }
    }

    /// <summary>The visible page's loader, for the loading bar above the page; null for pages that load at once.</summary>
    public PageLoader? PageLoader => (CurrentPage as ILoadingPage)?.Loader;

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
        SyncBar.ShowPage(item.SyncScope, item.SyncLabel);

        if (item.Page is IRefreshOnShow page)
        {
            page.Refresh();
        }
    }
}
