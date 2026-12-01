using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.App.ViewModels;
using EveIncomeCockpit.App.Views;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.App;

public sealed partial class App : Application, IDisposable
{
    private AppServices? _services;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { DataContext = StartUp() };
            desktop.Exit += (_, _) => Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private ViewModelBase StartUp()
    {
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

        var preferences = new UserPreferences(_services.Settings);

        return new ShellViewModel(_services, preferences, theme => ThemeApplier.Apply(this, theme));
    }

    public void Dispose()
    {
        _services?.Dispose();
        _services = null;
    }
}
