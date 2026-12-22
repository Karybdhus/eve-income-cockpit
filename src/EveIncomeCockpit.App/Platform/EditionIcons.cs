using EveIncomeCockpit.Infrastructure.Editions;

namespace EveIncomeCockpit.App.Platform;

/// <summary>The test app has an amber icon, so the taskbar and the sidebar tell the two apps apart.</summary>
internal static class EditionIcons
{
    public static Uri Window { get; } = Resource(AppEdition.Current.IsTest ? "app-test.ico" : "app.ico");

    public static Uri Sidebar { get; } = Resource(AppEdition.Current.IsTest ? "app-test.png" : "app.png");

    private static Uri Resource(string file)
    {
        return new Uri($"avares://EveIncomeCockpit.App/Resources/{file}");
    }
}
