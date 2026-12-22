using System.Globalization;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the backup section in the settings.
/// </summary>
public static partial class UiText
{
    public static string Backups => T("Sicherungen", "Backups");

    public static string BackupsNote => T(
        "Vor jedem Datenbank-Update entsteht automatisch eine Sicherung; die letzten drei bleiben. Eine Wiederherstellung ersetzt die Daten beim nächsten Start, die aktuellen werden vorher selbst gesichert.",
        "A backup is taken automatically before every database update; the last three are kept. A restore replaces the data at the next start; the current data is backed up first.");

    public static string BackupNow => T("Jetzt sichern", "Back up now");

    public static string RestoreBackup => T("Wiederherstellen", "Restore");

    public static string CancelRestore => T("Wiederherstellung abbrechen", "Cancel restore");

    public static string QuitApp => T("App beenden", "Quit app");

    public static string NoBackups => T("Noch keine Sicherung vorhanden.", "No backup yet.");

    public static string BackupCreated => T("Sicherung angelegt.", "Backup created.");

    public static string BackupFailed => T(
        "Sicherung fehlgeschlagen. Ist genug Platz auf dem Laufwerk?",
        "Backup failed. Is there enough space on the drive?");

    public static string BackupRestorePending(string backup)
    {
        return T(
            $"Beim nächsten Start wird „{backup}“ wiederhergestellt. Beende die App und öffne sie neu.",
            $"\"{backup}\" will be restored at the next start. Quit the app and open it again.");
    }

    public static string BackupRestoredAtStart(string backup)
    {
        return T($"Beim Start wiederhergestellt: {backup}", $"Restored at startup: {backup}");
    }

    public static string BackupRestoreFailed => T(
        "Die gewählte Sicherung war beschädigt und wurde nicht wiederhergestellt. Deine Daten sind unverändert.",
        "The chosen backup was damaged and was not restored. Your data is unchanged.");

    public static string BackupReason(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);

        return reason switch
        {
            "manual" => T("von Hand", "by hand"),
            "before-restore" => T("vor einer Wiederherstellung", "before a restore"),
            "before-copy" => T("vor einer frischen Kopie", "before a fresh copy"),
            _ when reason.StartsWith("before-v", StringComparison.Ordinal) => T("vor einem Update", "before an update"),
            _ => reason,
        };
    }

    public static string Megabytes(long bytes)
    {
        return string.Create(CultureInfo.CurrentCulture, $"{bytes / 1024m / 1024m:N0} MB");
    }
}
