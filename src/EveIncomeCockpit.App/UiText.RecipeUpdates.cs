namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the notice that offers newer industry recipes.
/// </summary>
public static partial class UiText
{
    public static string RecipeUpdateDownload => T("Herunterladen", "Download");

    public static string Later => T("Später", "Later");

    public static string RecipeUpdateDownloading => T(
        "Lade die neuen Industrie-Rezepte herunter (etwa 100 MB) …",
        "Downloading the new industry recipes (about 100 MB) …");

    public static string RecipeUpdateFailed => T(
        "Das Laden der Industrie-Rezepte ist fehlgeschlagen. Die bisherigen Rezepte bleiben in Gebrauch.",
        "Downloading the industry recipes failed. The current recipes stay in use.");

    public static string RecipeUpdateOffered(long build)
    {
        return T(
            $"CCP hat neue Spieldaten veröffentlicht (Build {build}). Sollen die Industrie-Rezepte daraus geladen werden? Der Download ist etwa 100 MB groß.",
            $"CCP has published new game data (build {build}). Download the industry recipes from it? The download is about 100 MB.");
    }

    public static string RecipeUpdateDone(long build)
    {
        return T(
            $"Die Industrie-Rezepte stammen jetzt aus Build {build}. Sie gelten ab dem nächsten Laden einer Seite.",
            $"The industry recipes now come from build {build}. They apply the next time a page loads.");
    }
}
