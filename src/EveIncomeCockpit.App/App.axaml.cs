using System.Globalization;

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

using EveIncomeCockpit.App.Diagnostics;
using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Platform;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.App.Updates;
using EveIncomeCockpit.App.ViewModels;
using EveIncomeCockpit.App.Views;
using EveIncomeCockpit.Infrastructure.Editions;
using EveIncomeCockpit.Infrastructure.Storage;

using Microsoft.Data.Sqlite;

namespace EveIncomeCockpit.App;

public sealed partial class App : Application, IDisposable
{
    // Two instances on one database would sync twice and race for the same rotating refresh tokens.
    // The test app has its own database and lock, so it runs beside the released app.
    private static readonly string SingleInstanceName = @"Local\" + AppEdition.Current.Id;

    private AppServices? _services;
    private UserPreferences? _preferences;
    private MainWindow? _window;
    private readonly Func<bool, IAppUpdater> _createUpdater;
    private IAppUpdater _updater;
    private UpdateResult _update = UpdateResult.NotInstalled;
    private UpdateNoticeViewModel? _startupNotice;
    private string? _installedVersion;
    private ThemeFollower? _themes;

    private ThemeFollower Themes => _themes ??= new ThemeFollower(this);
    private Mutex? _singleInstance;

    /// <summary>Without self-update, as the designer and the screenshot tool start it.</summary>
    public App()
        : this(_ => new NoAppUpdates())
    {
    }

    /// <param name="createUpdater">Gets whether beta versions are wanted.</param>
    public App(Func<bool, IAppUpdater> createUpdater)
    {
        _createUpdater = createUpdater;
        _updater = createUpdater(false);
    }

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
            LinkOpener.Use(_window.Launcher);
            desktop.Exit += (_, _) => OnExit();

            // The test app updates only when asked to, with the button in its settings.
            if (_singleInstance is not null && !AppEdition.Current.IsTest)
            {
                _ = CheckForUpdatesAsync();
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
            MoveLegacyData();
        }
        catch (IOException)
        {
            Themes.Use(ThemeCatalog.DefaultId);
            return new StartupErrorViewModel(UiText.DataMoveBlocked, new UpdateNoticeViewModel(RestartIntoUpdate));
        }

        _services = new AppServices(DatabasePath.Default(), TimeProvider.System);

        PrepareDatabaseFile(_services);

        if (!TryMigrate(_services) && !TryMigrateFreshCopy(_services))
        {
            return NewerDatabaseScreen();
        }

        _services.KeepDatabaseOpen();

        // Nothing can still be running after a restart; those steps continue with the next manual sync.
        _services.SyncRuns.InterruptRunningSteps();

        _preferences = new UserPreferences(_services.Settings);
        var newVersion = new InstalledVersionLog(_services.Settings).RecordStart(AppServices.Version);
        _installedVersion = AppEdition.Current.IsTest ? null : newVersion;
        UseLanguage(_preferences.Language);

        return CreateShell();
    }

    // The old folder belongs to the released app; the test app must leave it alone.
    private static void MoveLegacyData()
    {
        if (!AppEdition.Current.IsTest)
        {
            LegacyDataMove.MoveIfNeeded(DatabasePath.LegacyFolder(), DatabasePath.Default());
        }
    }

    // Deleting all data leaves the test app empty instead of filling it with a new copy at once.
    private static void PrepareDatabaseFile(AppServices services)
    {
        if (WipeScheduledData(services.Wipe))
        {
            services.RestoreStatus = UiText.DataWipedAtStart;
            return;
        }

        services.RestoreStatus = RestoreScheduledBackup(services.Restore);

        if (services.RealData is { } realData)
        {
            services.RealDataStatus = CopyRealData(realData.ApplyPending);
        }
    }

    private static bool TryMigrate(AppServices services)
    {
        try
        {
            services.Migrator.Migrate(services.DatabasePath);
            return true;
        }
        catch (NewerSchemaException)
        {
            return false;
        }
    }

    // Test builds of different branches can leave a newer schema behind; the test data is only a copy, so a fresh
    // one replaces it. The released app never replaces its data.
    private static bool TryMigrateFreshCopy(AppServices services)
    {
        if (services.RealData is not { SourceExists: true } realData)
        {
            return false;
        }

        services.RealDataStatus = CopyRealData(realData.CopyNow);

        return TryMigrate(services);
    }

    private static string CopyRealData(Func<bool> copy)
    {
        try
        {
            return copy() ? UiText.RealDataCopiedAtStart : "";
        }
        catch (Exception error) when (error is IOException or InvalidDataException or InvalidOperationException
                                          or UnauthorizedAccessException or SqliteException)
        {
            ErrorReporting.Log.Write("real data copy", error);
            return UiText.RealDataFailed;
        }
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
        var callbacks = new ShellCallbacks(Themes.Use, ChangeLanguage, UpdateTestBuildAsync);

        var shell = new ShellViewModel(_services!, _preferences!, callbacks)
        {
            UpdateNotice = new UpdateNoticeViewModel(RestartIntoUpdate),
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
        _updater = _createUpdater(UpdateChannel.WantsBetas(_preferences?.BetaUpdates, AppServices.Version));
        _update = await _updater.PrepareUpdateAsync(CancellationToken.None);

        if (_window?.DataContext is ShellViewModel shell)
        {
            ShowUpdate(shell.UpdateNotice);
        }

        _startupNotice?.ShowResult(_update, reportEveryOutcome: true);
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

    private async Task<UpdateResult> UpdateTestBuildAsync()
    {
        var result = await _updater.PrepareUpdateAsync(CancellationToken.None);

        if (result.State == UpdateState.ReadyAfterRestart)
        {
            SaveWindowPlacement();
            RestartIntoUpdate();
        }

        return result;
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
