using Avalonia;

using EveIncomeCockpit.App.Diagnostics;

using Velopack;

namespace EveIncomeCockpit.App;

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
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
    }
}
