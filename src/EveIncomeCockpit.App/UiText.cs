namespace EveIncomeCockpit.App;

/// <summary>
/// All user-facing text in one place until DE/EN localisation replaces it (release 0.1, step 6).
/// </summary>
public static class UiText
{
    public const string AppTitle = "Eve Income Cockpit";
    public const string Characters = "Charaktere";
    public const string Connect = "Mit EVE verbinden";
    public const string CancelLogin = "Anmeldung abbrechen";
    public const string Disconnect = "Trennen";
    public const string Connected = "verbunden";
    public const string Disconnected = "getrennt";
    public const string NoModules = "keine Module aktiv";
    public const string NoCharacters = "Noch kein Charakter verbunden.";
    public const string WaitingForBrowser = "Bitte im Browser bei EVE anmelden und den Charakter wählen …";
    public const string LoginCancelled = "Anmeldung abgebrochen.";
    public const string NewerDatabase =
        "Die Datenbank stammt von einer neueren Version von Eve Income Cockpit. Bitte die App aktualisieren. "
        + "Die Daten wurden nicht verändert.";

    public static string LoginSucceeded(string name)
    {
        return $"{name} ist verbunden.";
    }

    public static string LoginFailed(string reason)
    {
        return $"Anmeldung fehlgeschlagen: {reason}";
    }
}
