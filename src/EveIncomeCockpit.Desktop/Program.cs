using Avalonia;

using EveIncomeCockpit.App.Diagnostics;
using EveIncomeCockpit.Desktop.Updates;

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
        return AppBuilder.Configure(() => new App.App(includeBetas => new VelopackUpdater(includeBetas)))
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
    }
}
