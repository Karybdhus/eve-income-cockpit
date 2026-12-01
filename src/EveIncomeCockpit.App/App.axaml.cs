using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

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

    private MainWindowViewModel StartUp()
    {
        _services = new AppServices(DatabasePath.Default(), TimeProvider.System);

        try
        {
            _services.Migrator.Migrate(_services.DatabasePath);
        }
        catch (NewerSchemaException)
        {
            return new MainWindowViewModel(UiText.NewerDatabase);
        }

        return new MainWindowViewModel(_services);
    }

    public void Dispose()
    {
        _services?.Dispose();
        _services = null;
    }
}
