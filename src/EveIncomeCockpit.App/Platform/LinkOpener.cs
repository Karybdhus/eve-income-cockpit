using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace EveIncomeCockpit.App.Platform;

/// <summary>
/// Opens web pages and folders through the launcher of the app's window, which every platform provides; starting
/// a process by hand works on desktops only.
/// </summary>
public static class LinkOpener
{
    private static ILauncher? s_launcher;

    /// <summary>Set once the main window or view exists; before that, nothing can be opened.</summary>
    public static void Use(ILauncher launcher)
    {
        s_launcher = launcher;
    }

    public static void OpenPage(Uri url)
    {
        ArgumentNullException.ThrowIfNull(url);

        Dispatcher.UIThread.Post(() => _ = s_launcher?.LaunchUriAsync(url));
    }

    public static void OpenFolder(string path)
    {
        Dispatcher.UIThread.Post(() => _ = s_launcher?.LaunchDirectoryInfoAsync(new DirectoryInfo(path)));
    }
}
