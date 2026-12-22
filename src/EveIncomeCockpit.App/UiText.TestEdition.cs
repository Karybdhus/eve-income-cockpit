namespace EveIncomeCockpit.App;

/// <summary>
/// Texts only the test app shows: how it gets newer test builds and fresh data.
/// </summary>
public static partial class UiText
{
    public static string TestBuild => T("Testversion aktualisieren", "Update the test app");

    public static string TestBuildNote => T(
        "Holt den neuesten Teststand von diesem Rechner und startet die App neu. Deine Testdaten bleiben erhalten.",
        "Gets the newest test build from this computer and restarts the app. Your test data is kept.");

    public static string TestBuildUpdate => T("Aktualisieren", "Update");

    public static string TestBuildUpdating => T("Suche nach einem neueren Teststand …", "Looking for a newer test build …");

    public static string TestBuildRestarting => T("Neuer Teststand geladen, die App startet neu …", "New test build loaded, the app is restarting …");

    public static string TestBuildUpToDate => T("Du hast schon den neuesten Teststand.", "You already have the newest test build.");

    public static string TestBuildFailed => T(
        "Der neue Teststand konnte nicht geladen werden. Vielleicht wird er gerade gebaut; versuche es gleich noch einmal.",
        "The new test build could not be loaded. It may still be building; try again in a moment.");

    public static string TestBuildNotAvailable => T(
        "Diese Testversion findet auf diesem Rechner keine neueren Teststände.",
        "This test app finds no newer test builds on this computer.");

    public static string RealData => T("Echte Daten übernehmen", "Copy real data");

    public static string RealDataNote => T(
        "Die Testversion hat eigene Daten. Hier holst du eine frische Kopie aus der installierten App; deren Daten werden nur gelesen. Logins werden nicht kopiert, die bisherigen Testdaten werden vorher gesichert.",
        "The test app has its own data. Here you get a fresh copy from the installed app, whose data is only read. Logins are not copied, and the current test data is backed up first.");

    public static string RealDataCopy => T("Frische Kopie holen", "Get a fresh copy");

    public static string RealDataPending => T(
        "Beim nächsten Start werden die Testdaten durch eine frische Kopie ersetzt. Beende die App und öffne sie neu.",
        "The test data will be replaced by a fresh copy at the next start. Quit the app and open it again.");

    public static string RealDataCancel => T("Kopie abbrechen", "Cancel copy");

    public static string RealDataMissing => T(
        "Keine Daten der installierten App gefunden.",
        "No data of the installed app was found.");

    public static string RealDataCopiedAtStart => T(
        "Die Daten der installierten App wurden beim Start kopiert.",
        "The installed app's data was copied at startup.");

    public static string RealDataFailed => T(
        "Die Daten der installierten App konnten nicht kopiert werden. Die Testdaten sind unverändert.",
        "The installed app's data could not be copied. The test data is unchanged.");
}
