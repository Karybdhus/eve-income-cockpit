using Avalonia;

using EveIncomeCockpit.App.Diagnostics;
using EveIncomeCockpit.App.Updates;
using EveIncomeCockpit.Desktop.Updates;
using EveIncomeCockpit.Infrastructure.Editions;

using Velopack;

namespace EveIncomeCockpit.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Must run first: handles install, update and uninstall hooks before any UI starts.
        VelopackApp.Build().Run();
        ErrorReporting.WatchProcess();

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Also used by the Avalonia designer.
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure(() => new App.App(Updater))
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
    }

    // The published releases are the other app; the test app must never replace itself with one.
    private static IAppUpdater Updater(bool includeBetas)
    {
        if (!AppEdition.Current.IsTest)
        {
            return VelopackUpdater.FromPublishedReleases(includeBetas);
        }

        return Directory.Exists(AppEdition.TestBuildFolder)
            ? VelopackUpdater.FromFolder(AppEdition.TestBuildFolder)
            : new NoAppUpdates();
    }
}
