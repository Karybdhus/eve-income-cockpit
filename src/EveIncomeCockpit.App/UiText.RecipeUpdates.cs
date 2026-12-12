namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the notice that offers newer static game data.
/// </summary>
public static partial class UiText
{
    public static string RecipeUpdateDownload => T("Herunterladen", "Download");

    public static string Later => T("Später", "Later");

    public static string RecipeUpdateDownloading(int? percent)
    {
        return percent switch
        {
            null => T("Lade die geänderten Spieldaten …", "Downloading the changed game data …"),
            < 100 => T($"Lade die geänderten Spieldaten … {percent} %", $"Downloading the changed game data … {percent} %"),
            _ => T("Lese die Spieldaten ein …", "Reading the game data …"),
        };
    }

    public static string RecipeUpdateFailed => T(
        "Das Laden der Spieldaten ist fehlgeschlagen. Die bisherigen Daten bleiben in Gebrauch.",
        "Downloading the game data failed. The current data stays in use.");

    public static string RecipeUpdateOffered(long build)
    {
        return T(
            $"CCP hat neue Spieldaten veröffentlicht (Build {build}). Daraus stammen Industrie-Rezepte, Item-Namen und -Gruppen, Sonnensysteme und PI-Schemata, ohne dass ESI dafür gefragt wird. Laden? Es kommen nur die geänderten Teile, meist wenige MB, höchstens etwa 30 MB.",
            $"CCP has published new game data (build {build}). It provides industry recipes, item names and groups, solar systems and PI schematics without asking ESI. Download it? Only the changed parts are fetched, usually a few MB, at most about 30 MB.");
    }

    public static string RecipeUpdateDone(long build)
    {
        return T(
            $"Die Spieldaten stammen jetzt aus Build {build}. Sie gelten ab dem nächsten Laden einer Seite.",
            $"The game data now comes from build {build}. It applies the next time a page loads.");
    }
}
