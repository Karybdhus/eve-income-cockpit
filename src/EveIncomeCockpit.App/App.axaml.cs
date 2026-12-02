using System.Globalization;

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.App.ViewModels;
using EveIncomeCockpit.App.Views;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.App;

public sealed partial class App : Application, IDisposable
{
    private AppServices? _services;
    private UserPreferences? _preferences;
    private MainWindow? _window;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _window = new MainWindow { DataContext = StartUp() };
            desktop.MainWindow = _window;
            desktop.Exit += (_, _) => Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private ViewModelBase StartUp()
    {
        UseLanguage(UiLanguages.FromSystem(CultureInfo.CurrentUICulture));
        _services = new AppServices(DatabasePath.Default(), TimeProvider.System);

        try
        {
            _services.Migrator.Migrate(_services.DatabasePath);
        }
        catch (NewerSchemaException)
        {
            ThemeApplier.Apply(this, ThemeCatalog.Find(ThemeCatalog.DefaultId));
            return new StartupErrorViewModel(UiText.NewerDatabase);
        }

        // Nothing can still be running after a restart; those steps continue with the next manual sync.
        _services.SyncRuns.InterruptRunningSteps();

        _preferences = new UserPreferences(_services.Settings);
        UseLanguage(_preferences.Language);

        return CreateShell();
    }

    private ShellViewModel CreateShell()
    {
        var callbacks = new ShellCallbacks(theme => ThemeApplier.Apply(this, theme), ChangeLanguage);

        return new ShellViewModel(_services!, _preferences!, callbacks);
    }

    // Views read their texts when they are built, so a new shell replaces the old one.
    private void ChangeLanguage(UiLanguage language)
    {
        UseLanguage(language);

        // Posted so the selection control that triggered the change finishes before its view is replaced.
        Dispatcher.UIThread.Post(() =>
        {
            var shell = CreateShell();
            shell.OpenSettings();
            _window!.DataContext = shell;
        });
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
    }
}
