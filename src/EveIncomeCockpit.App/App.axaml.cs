using System.Globalization;

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

using EveIncomeCockpit.App.Diagnostics;
using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.App.Updates;
using EveIncomeCockpit.App.ViewModels;
using EveIncomeCockpit.App.Views;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.App;

public sealed partial class App : Application, IDisposable
{
    // Two instances on one database would sync twice and race for the same rotating refresh tokens.
    private const string SingleInstanceName = @"Local\EveIncomeCockpit";

    private AppServices? _services;
    private UserPreferences? _preferences;
    private MainWindow? _window;
    private AppUpdater _updater = new(includeBetas: false);
    private UpdateResult _update = UpdateResult.NotInstalled;
    private UpdateNoticeViewModel? _startupNotice;
    private RecipeUpdateNoticeViewModel? _recipeNotice;
    private string? _installedVersion;
    private ThemeFollower? _themes;

    private ThemeFollower Themes => _themes ??= new ThemeFollower(this);
    private Mutex? _singleInstance;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _window = new MainWindow { DataContext = StartUp() };
            _window.Restore(_preferences?.WindowPlacement);
            _window.Closing += (_, _) => SaveWindowPlacement();
            desktop.MainWindow = _window;
            desktop.Exit += (_, _) => OnExit();

            if (_singleInstance is not null)
            {
                _ = CheckForUpdatesAsync();
                _ = CheckForRecipesAsync();
            }

            _ = SyncOnStartAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private ViewModelBase StartUp()
    {
        PageLoader.InBackground = true;
        ErrorReporting.WatchInterface();

        UseLanguage(UiLanguages.FromSystem(CultureInfo.CurrentUICulture));

        _singleInstance = new Mutex(initiallyOwned: true, SingleInstanceName, out var isFirstInstance);

        if (!isFirstInstance)
        {
            // Only the running instance may download and install updates.
            _singleInstance.Dispose();
            _singleInstance = null;
            Themes.Use(ThemeCatalog.DefaultId);
            return new StartupErrorViewModel(UiText.AlreadyRunning, new UpdateNoticeViewModel(() => { }));
        }

        try
        {
            LegacyDataMove.MoveIfNeeded(DatabasePath.LegacyFolder(), DatabasePath.Default());
        }
        catch (IOException)
        {
            Themes.Use(ThemeCatalog.DefaultId);
            return new StartupErrorViewModel(UiText.DataMoveBlocked, new UpdateNoticeViewModel(RestartIntoUpdate));
        }

        _services = new AppServices(DatabasePath.Default(), TimeProvider.System);

        _services.RestoreStatus = WipeScheduledData(_services.Wipe) ? UiText.DataWipedAtStart : RestoreScheduledBackup(_services.Restore);

        try
        {
            _services.Migrator.Migrate(_services.DatabasePath);
        }
        catch (NewerSchemaException)
        {
            return NewerDatabaseScreen();
        }

        _services.KeepDatabaseOpen();

        // Nothing can still be running after a restart; those steps continue with the next manual sync.
        _services.SyncRuns.InterruptRunningSteps();

        _recipeNotice = new RecipeUpdateNoticeViewModel(DownloadStaticDataAsync);
        _preferences = new UserPreferences(_services.Settings);
        _installedVersion = new InstalledVersionLog(_services.Settings).RecordStart(AppServices.Version);
        UseLanguage(_preferences.Language);

        return CreateShell();
    }

    private static bool WipeScheduledData(DataWipe wipe)
    {
        try
        {
            return wipe.ApplyPending();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ErrorReporting.Log.Write("data wipe", error);
            return false;
        }
    }

    private static string RestoreScheduledBackup(BackupRestore restore)
    {
        try
        {
            return restore.ApplyPending() is { } restored ? UiText.BackupRestoredAtStart(BackupRowViewModel.Describe(restored)) : "";
        }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            ErrorReporting.Log.Write("backup restore", error);
            return UiText.BackupRestoreFailed;
        }
    }

    private ShellViewModel CreateShell()
    {
        var callbacks = new ShellCallbacks(Themes.Use, ChangeLanguage);

        var shell = new ShellViewModel(_services!, _preferences!, callbacks)
        {
            UpdateNotice = new UpdateNoticeViewModel(RestartIntoUpdate),
            RecipeNotice = _recipeNotice!,
            ErrorNotice = ErrorReporting.Notice ??= new ErrorNoticeViewModel(ErrorReporting.OpenLogFolder),
        };
        ShowUpdate(shell.UpdateNotice);

        return shell;
    }

    // Views read their texts when they are built, so a new shell replaces the old one.
    private void ChangeLanguage(UiLanguage language)
    {
        UseLanguage(language);

        // Posted so the selection control that triggered the change finishes before its view is replaced.
        Dispatcher.UIThread.Post(() =>
        {
            (_window!.DataContext as ShellViewModel)?.SyncBar.Dispose();
            var shell = CreateShell();
            shell.OpenSettings();
            _window!.DataContext = shell;
        });
    }

    private async Task CheckForUpdatesAsync()
    {
        _updater = new AppUpdater(UpdateChannel.WantsBetas(_preferences?.BetaUpdates, AppServices.Version));
        _update = await _updater.PrepareUpdateAsync(CancellationToken.None);

        if (_window?.DataContext is ShellViewModel shell)
        {
            ShowUpdate(shell.UpdateNotice);
        }

        _startupNotice?.ShowResult(_update, reportEveryOutcome: true);
    }

    // New static data files change what the cached books compute, without a commit to the database.
    private async Task<long> DownloadStaticDataAsync(IProgress<int> progress, CancellationToken cancellationToken)
    {
        var build = await _services!.RecipeUpdater.DownloadAsync(progress, cancellationToken);
        _services.DataVersion.Bump();

        return build;
    }

    // Only a check at startup; the download waits for the user's consent in the notice.
    private async Task CheckForRecipesAsync()
    {
        if (_services is null || _recipeNotice is null)
        {
            return;
        }

        if (await _services.RecipeUpdater.NewerBuildAsync(CancellationToken.None) is { } build)
        {
            _recipeNotice.Offer(build);
        }
    }

    // Only when the user switched it on; otherwise a sync starts from the button alone.
    private async Task SyncOnStartAsync()
    {
        if (_preferences is not { SyncOnStart: true })
        {
            return;
        }

        if (_window?.DataContext is ShellViewModel shell)
        {
            await shell.SyncBar.SyncNowCommand.ExecuteAsync(null);
        }
    }

    // A downloaded version wins over the note about the update that was just installed, which shows once.
    private void ShowUpdate(UpdateNoticeViewModel notice)
    {
        if (_update.State == UpdateState.ReadyAfterRestart)
        {
            notice.ShowResult(_update, reportEveryOutcome: false);
        }
        else if (_installedVersion is { } installed)
        {
            notice.ShowInstalled(installed);
        }

        _installedVersion = null;
    }

    // The app cannot be used with this database; only a newer app version helps, so the check is shown.
    private StartupErrorViewModel NewerDatabaseScreen()
    {
        Themes.Use(ThemeCatalog.DefaultId);

        _startupNotice = new UpdateNoticeViewModel(RestartIntoUpdate);
        _startupNotice.ShowChecking();

        return new StartupErrorViewModel(UiText.NewerDatabase, _startupNotice);
    }

    private void RestartIntoUpdate()
    {
        (_window?.DataContext as ShellViewModel)?.SyncBar.Dispose();
        Dispose();
        _updater.RestartIntoUpdate();
    }

    // Only a started shell has preferences; a startup error screen leaves the last good placement alone.
    private void SaveWindowPlacement()
    {
        if (_preferences is not null && _window is not null)
        {
            _preferences.WindowPlacement = _window.Placement();
        }
    }

    private void OnExit()
    {
        _updater.ApplyOnExit();
        Dispose();
    }

    private static void UseLanguage(UiLanguage language)
    {
        UiText.Language = language;
        CultureInfo.CurrentUICulture = UiLanguages.Culture(language);
    }

    public void Dispose()
    {
        _services?.Dispose();
        _services = null;
        _singleInstance?.Dispose();
        _singleInstance = null;
    }
}
