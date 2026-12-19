using Avalonia.Threading;

using EveIncomeCockpit.App.Platform;
using EveIncomeCockpit.App.ViewModels;
using EveIncomeCockpit.Infrastructure.Diagnostics;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.App.Diagnostics;

/// <summary>
/// Catches every error nothing else handled: it goes to the error log, and errors on the UI thread or in a page
/// load show a notice instead of closing the app. A crash outside the UI thread is still logged before the process ends.
/// </summary>
internal static class ErrorReporting
{
    public static ErrorLog Log { get; } = new(Path.Combine(Path.GetDirectoryName(DatabasePath.Default())!, "logs"), TimeProvider.System);

    /// <summary>The notice the shell shows; set once the window exists.</summary>
    public static ErrorNoticeViewModel? Notice { get; set; }

    /// <summary>Before any UI exists: process crashes and forgotten background tasks.</summary>
    public static void WatchProcess()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Log.Write("crash", e.ExceptionObject as Exception ?? new InvalidOperationException(e.ExceptionObject?.ToString()));

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log.Write("background task", e.Exception);
            e.SetObserved();
        };
    }

    /// <summary>Once the UI runs: errors there and in background page loads keep the app open.</summary>
    public static void WatchInterface()
    {
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            Log.Write("interface", e.Exception);
            e.Handled = true;
            Notice?.Show();
        };

        PageLoader.Failed = error =>
        {
            Log.Write("page load", error);
            Notice?.Show();
        };
    }

    public static void OpenLogFolder()
    {
        Directory.CreateDirectory(Log.Folder);
        LinkOpener.OpenFolder(Log.Folder);
    }
}
