namespace EveIncomeCockpit.App;

/// <summary>
/// Texts for disconnecting characters and for deleting all data.
/// </summary>
public static partial class UiText
{
    public static string DisconnectedAtCcp(string character)
    {
        return T(
            $"{character} ist getrennt, auch bei CCP. Der gespeicherte Verlauf bleibt für eine spätere Verbindung.",
            $"{character} is disconnected, also at CCP. The stored history stays for a later reconnect.");
    }

    public static string DisconnectedLocallyOnly(string character)
    {
        return T(
            $"{character} ist hier getrennt, aber CCP war nicht erreichbar. Entziehe der App den Zugriff bei Bedarf auf der EVE-Supportseite unter „Third Party Applications“.",
            $"{character} is disconnected here, but CCP could not be reached. If you like, revoke the app's access on the EVE support site under \"Third Party Applications\".");
    }

    public static string DataWipe => T("Alle Daten löschen", "Delete all data");

    public static string DataWipeNote => T(
        "Löscht Datenbank, Einstellungen, Anmeldungen und Sicherungen. Alle Charaktere werden vorher auch bei CCP getrennt. Spieldaten und das Fehlerprotokoll bleiben.",
        "Deletes the database, settings, logins and backups. Every character is disconnected at CCP first. Game data and the error log stay.");

    public static string DataWipeAsk => T("Alle Daten löschen …", "Delete all data …");

    public static string DataWipeConfirm => T(
        "Wirklich alles löschen? Das lässt sich nicht rückgängig machen, auch nicht über eine Sicherung.",
        "Really delete everything? This cannot be undone, not even from a backup.");

    public static string DataWipeDelete => T("Ja, alles löschen", "Yes, delete everything");

    public static string DataWipeKeep => T("Abbrechen", "Cancel");

    public static string DataWipePending => T(
        "Beim nächsten Start sind alle Daten gelöscht. Beende die App, um es abzuschließen.",
        "All data will be gone at the next start. Quit the app to finish.");

    public static string DataWipeRevokeIncomplete => T(
        "CCP war nicht für jeden Charakter erreichbar; entziehe der App den Zugriff bei Bedarf auf der EVE-Supportseite.",
        "CCP could not be reached for every character; if you like, revoke the app's access on the EVE support site.");

    public static string DataWipeCancel => T("Löschen abbrechen", "Cancel deletion");

    public static string DataWipeCancelled => T(
        "Löschen abgebrochen. Die Charaktere bleiben getrennt; verbinde sie bei Bedarf neu.",
        "Deletion cancelled. The characters stay disconnected; reconnect them if needed.");

    public static string DataWipedAtStart => T("Alle Daten wurden gelöscht.", "All data was deleted.");
}
