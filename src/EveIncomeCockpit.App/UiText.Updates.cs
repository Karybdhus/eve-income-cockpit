namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the update notice.
/// </summary>
public static partial class UiText
{
    public static string UpdateChecking => T(
        "Suche nach einer neueren Version …",
        "Looking for a newer version …");

    public static string UpdateNothingNewer => T(
        "Es gibt noch keine neuere Version. Sobald eine erscheint, lädt die App sie beim Start automatisch herunter.",
        "There is no newer version yet. As soon as one is released, the app downloads it automatically at startup.");

    public static string UpdateCheckFailed => T(
        "Die Suche nach einer neueren Version ist fehlgeschlagen. Bitte die Internetverbindung prüfen und die App neu starten.",
        "Looking for a newer version failed. Please check the internet connection and restart the app.");

    public static string RestartNow => T("Jetzt neu starten", "Restart now");

    public static string BetaUpdates => T("Beta-Versionen erhalten", "Receive beta versions");

    public static string BetaUpdatesNote => T(
        "Betas bringen Neues früher, können aber Fehler haben. Gilt ab dem nächsten Start.",
        "Betas bring new features earlier but may contain bugs. Applies from the next start.");

    public static string WhatsNew => T("Was ist neu?", "What's new?");

    public static string Dismiss => T("Ausblenden", "Dismiss");

    public static string UpdateReady(string version)
    {
        return T(
            $"Version {version} ist heruntergeladen. Ein Neustart aktualisiert die App sofort, sonst geschieht es beim Schließen.",
            $"Version {version} has been downloaded. Restart to update now; otherwise the app updates when it closes.");
    }

    public static string UpdateInstalled(string version)
    {
        return T(
            $"Eve Income Cockpit wurde auf Version {version} aktualisiert.",
            $"Eve Income Cockpit has been updated to version {version}.");
    }
}
