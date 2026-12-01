using EveIncomeCockpit.Core.Authorization;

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
    public const string ConsentExplanation =
        "Der Login fragt nur deine Identität ab. Danach wählst du pro Charakter die Module und erteilst mit "
        + "„Freigaben erteilen“ in einem einzigen CCP-Login genau die Rechte, die diese Module brauchen.";
    public const string Settings = "Einstellungen";
    public const string Appearance = "Darstellung";
    public const string Theme = "Theme";
    public const string ResolutionThisScreen = "Auflösung dieses Bildschirms";
    public const string ResolutionAutomatic = "Automatisch";
    public const string CompactSidebar = "Seitenleiste nur mit Symbolen";
    public const string NewerDatabase =
        "Die Datenbank stammt von einer neueren Version von Eve Income Cockpit. Bitte die App aktualisieren. "
        + "Die Daten wurden nicht verändert.";

    public const string Modules = "Module";
    public const string ModuleComingLater = "(kommt später)";
    public const string GrantPermissions = "Freigaben erteilen";
    public const string PermissionsCurrent = "Freigaben aktuell";
    public const string PermissionsReducible = "Nicht mehr benötigte Freigaben können entfernt werden.";

    public static string PermissionsMissing(IEnumerable<DataModule> modules)
    {
        return "Freigabe nötig für: " + string.Join(", ", modules.Select(ModuleName));
    }
    public const string SyncNow = "Jetzt synchronisieren";
    public const string SyncRunning = "Synchronisiere …";
    public const string SyncNothingToDo = "Nichts zu synchronisieren: noch kein Modul mit Datenquelle aktiv.";
    public const string NeverSynced = "noch nie vollständig synchronisiert";

    public static string ModuleName(DataModule module)
    {
        return module switch
        {
            DataModule.Income => "Einnahmen",
            DataModule.Contracts => "Verträge",
            DataModule.Mining => "Mining",
            DataModule.Ratting => "Ratting",
            DataModule.Sales => "Handel",
            DataModule.Industry => "Industrie",
            DataModule.Assets => "Vermögen",
            DataModule.FeeBasis => "Gebührenbasis (Skills, Standings)",
            DataModule.LocationNames => "Standortnamen",
            DataModule.PlanetaryIndustry => "Planetare Industrie",
            DataModule.SkillQueue => "Skill-Warteschlange",
            DataModule.Implants => "Implantate",
            DataModule.Clones => "Klone",
            DataModule.StructureMarkets => "Strukturmärkte",
            DataModule.Corporation => "Corporation",
            _ => module.ToString(),
        };
    }

    public static string LastCompleteSync(DateTimeOffset? at)
    {
        return at is { } time ? $"zuletzt vollständig: {time.ToLocalTime():dd.MM.yyyy HH:mm}" : NeverSynced;
    }

    public static string SyncSummary(int succeeded, int failed, int waiting, DateTimeOffset? nextRetry)
    {
        var summary = $"Letzter Lauf: {succeeded} erfolgreich, {failed} mit Fehler";

        return waiting > 0 && nextRetry is { } retry
            ? $"{summary}, {waiting} warten bis {retry.ToLocalTime():HH:mm} Uhr."
            : summary + ".";
    }

    public static string LoginSucceeded(string name)
    {
        return $"{name} ist verbunden.";
    }

    public static string LoginFailed(string reason)
    {
        return $"Anmeldung fehlgeschlagen: {reason}";
    }
}
