using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Editions;

namespace EveIncomeCockpit.App;

/// <summary>
/// All user-facing text in German and English. Views read it when they are built,
/// so the shell is rebuilt after a language change.
/// </summary>
public static partial class UiText
{
    public static UiLanguage Language { get; set; } = UiLanguage.German;

    public static string AppTitle => AppEdition.Current.Title;

    /// <summary>The name beside the logo in the sidebar.</summary>
    public static string AppShortTitle => AppTitle["Eve ".Length..];

    /// <summary>The test app also names the branch and time it was built from.</summary>
    public static string WindowTitle => AppEdition.BuildOrigin.Length == 0 ? AppTitle : $"{AppTitle} – {AppEdition.BuildOrigin}";

    // Navigation
    public static string Overview => T("Übersicht", "Overview");
    public static string Income => T("Einnahmen", "Income");
    public static string Assets => T("Vermögen", "Assets");
    public static string Contracts => T("Verträge", "Contracts");
    public static string Trading => T("Handel", "Trading");
    public static string Industry => T("Industrie", "Industry");
    public static string PlanetaryIndustryShort => "PI";
    public static string CorporationShort => "Corp";
    public static string Characters => T("Charaktere", "Characters");
    public static string Settings => T("Einstellungen", "Settings");

    // Characters and login
    public static string Connect => T("Mit EVE verbinden", "Connect with EVE");
    public static string CancelLogin => T("Anmeldung abbrechen", "Cancel login");
    public static string Disconnect => T("Trennen", "Disconnect");
    public static string Connected => T("verbunden", "connected");
    public static string Disconnected => T("getrennt", "disconnected");
    public static string NoCharacters => T("Noch kein Charakter verbunden.", "No character connected yet.");
    public static string WaitingForBrowser => T(
        "Bitte im Browser bei EVE anmelden und den Charakter wählen …",
        "Please log in to EVE in your browser and pick the character …");
    public static string LoginCancelled => T("Anmeldung abgebrochen.", "Login cancelled.");
    public static string ConsentExplanation => T(
        "Der Login fragt nur deine Identität ab. Danach wählst du pro Charakter die Module und erteilst mit "
        + "„Freigaben erteilen“ in einem einzigen CCP-Login genau die Rechte, die diese Module brauchen.",
        "The login only asks for your identity. Then pick the modules per character and use "
        + "\"Grant permissions\" to grant exactly the rights these modules need, in a single CCP login.");

    // Modules and permissions
    public static string Modules => T("Module", "Modules");
    public static string TradingCharacter => T("Handelscharakter", "Trading character");
    public static string TradingCharacterHint => T(
        "Käufe aller Handelscharaktere bilden einen gemeinsamen Bestand. Andere Charaktere verkaufen nur, was sie selbst gekauft oder per Vertrag erhalten haben.",
        "Purchases of all trading characters form one shared stock. Other characters sell only what they bought themselves or received by contract.");
    public static string GrantPermissions => T("Freigaben erteilen", "Grant permissions");
    public static string PermissionsCurrent => T("Freigaben aktuell", "Permissions up to date");
    public static string PermissionsReducible => T(
        "Nicht mehr benötigte Freigaben können entfernt werden.",
        "Permissions no longer needed can be removed.");

    // Sync
    public static string SyncNow => T("Alles syncen", "Sync all");
    public static string SyncThisPage => T("Seite syncen", "Sync page");
    public static string SyncWalletOnly => T("Nur Wallet syncen", "Sync wallet only");
    public static string BackToTop => T("Nach oben", "Back to top");
    public static string SyncRunning => T("Synchronisiere …", "Syncing …");
    public static string SyncNothingToDo => T(
        "Nichts zu synchronisieren: noch kein Modul aktiv.",
        "Nothing to sync: no module is active yet.");
    public static string NeverSynced => T("noch nie vollständig synchronisiert", "never fully synced");

    // Settings
    public static string Appearance => T("Darstellung", "Appearance");
    public static string Theme => "Theme";
    public static string ThemeFollowSystem => T("Wie System", "Follow system");
    public static string LanguageLabel => T("Sprache", "Language");
    public static string CompactSidebar => T("Seitenleiste nur mit Symbolen", "Sidebar with icons only");

    // Startup
    public static string NewerDatabase => T(
        "Die Datenbank stammt von einer neueren Version von Eve Income Cockpit. Bitte die App aktualisieren. "
        + "Die Daten wurden nicht verändert.",
        "The database comes from a newer version of Eve Income Cockpit. Please update the app. "
        + "The data was not changed.");

    public static string AlreadyRunning => T(
        $"{AppTitle} läuft bereits. Bitte das offene Fenster verwenden.",
        $"{AppTitle} is already running. Please use the open window.");

    public static string DataMoveBlocked => T(
        "Die Daten werden in einen eigenen Ordner umgezogen, aber die alte Datenbank ist noch geöffnet. "
        + "Bitte alle Fenster von Eve Income Cockpit schließen und neu starten. Die Daten wurden nicht verändert.",
        "The data is moving to its own folder, but the old database is still open. "
        + "Please close every Eve Income Cockpit window and start again. The data was not changed.");

    public static string DataFolder => T("Datenordner", "Data folder");

    public static string UnusedDatabase(string path)
    {
        return T($"Achtung: Hier liegt eine weitere Datenbank, die diese App nicht nutzt: {path}",
            $"Warning: another database that this app does not use lies here: {path}");
    }

    public static string PermissionsMissing(IEnumerable<DataModule> modules)
    {
        return T("Freigabe nötig für: ", "Permission needed for: ") + string.Join(", ", modules.Select(ModuleName));
    }

    public static string ModuleName(DataModule module)
    {
        return module switch
        {
            DataModule.Income => "Wallet",
            DataModule.Contracts => Contracts,
            DataModule.Mining => "Mining",
            DataModule.Industry => Industry,
            DataModule.Assets => Assets,
            DataModule.FeeBasis => T("Skills und Standings", "Skills and standings"),
            DataModule.PlanetaryIndustry => T("Planetare Industrie", "Planetary industry"),
            DataModule.Corporation => "Corporation",
            DataModule.Incursions => T("Loyalitätspunkte", "Loyalty points"),
            _ => module.ToString(),
        };
    }

    /// <summary>
    /// The pages a module feeds, so it is clear that ratting and trading come from the wallet. Empty where the module only
    /// feeds the page of its own name.
    /// </summary>
    public static string ModuleUsage(DataModule module)
    {
        string[] pages = module switch
        {
            DataModule.Income => [Overview, Income, Trading, Ratting, IncursionsPage, LoyaltyStorePage, Industry, SessionsPage],
            DataModule.Contracts => [Contracts, Trading, StockPage],
            DataModule.Assets => [Assets, StockPage, Trading, Ratting],
            DataModule.FeeBasis => [Trading],
            DataModule.Corporation => [CorporationShort, BuybackPage],
            DataModule.Incursions => [IncursionsPage, LoyaltyStorePage],
            _ => [],
        };

        return pages.Length == 0 ? "" : T("Für ", "For ") + string.Join(", ", pages);
    }

    public static string LastCompleteSync(DateTimeOffset? at)
    {
        return at is { } time
            ? T("zuletzt vollständig: ", "last full sync: ") + Format(time, "g")
            : NeverSynced;
    }

    public static string SyncSummary(int succeeded, int failed, int waiting, DateTimeOffset? nextRetry)
    {
        var summary = T(
            $"Letzter Lauf: {succeeded} erfolgreich, {failed} mit Fehler",
            $"Last run: {succeeded} succeeded, {failed} failed");

        if (waiting > 0 && nextRetry is { } retry)
        {
            return summary + T($", {waiting} warten bis {Format(retry, "t")} Uhr.", $", {waiting} waiting until {Format(retry, "t")}.");
        }

        return summary + ".";
    }

    public static string AppVersion(string version)
    {
        return AppEdition.BuildOrigin.Length == 0 ? $"{AppTitle} {version}" : $"{AppTitle} {version} · {AppEdition.BuildOrigin}";
    }


    public static string FullSyncReady => T("Neue Daten abrufbar", "New data available");

    public static string NextFullSync(DateTimeOffset at, TimeSpan remaining)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));

        return T($"Neue Daten ab {Format(at, "t")} (in {minutes} min)", $"New data from {Format(at, "t")} (in {minutes} min)");
    }

    public static string LoginDoneTitle => T("Anmeldung abgeschlossen", "Login complete");
    public static string LoginDoneHint => T(
        "Du kannst dieses Fenster schließen und zu Eve Income Cockpit zurückkehren.",
        "You can close this window and return to Eve Income Cockpit.");

    public static string LoginSucceeded(string name)
    {
        return T($"{name} ist verbunden.", $"{name} is connected.");
    }

    public static string LoginFailed(string reason)
    {
        return T($"Anmeldung fehlgeschlagen: {reason}", $"Login failed: {reason}");
    }

    /// <summary>Explanations under the tiles help while building; the finished product leaves them out.</summary>
#if DEBUG
    public static bool ShowDevelopmentNotes => true;
#else
    public static bool ShowDevelopmentNotes => false;
#endif

    private static string T(string german, string english)
    {
        return Language == UiLanguage.English ? english : german;
    }

    private static string Format(DateTimeOffset time, string pattern)
    {
        return time.ToLocalTime().ToString(pattern, UiLanguages.Culture(Language));
    }
}
