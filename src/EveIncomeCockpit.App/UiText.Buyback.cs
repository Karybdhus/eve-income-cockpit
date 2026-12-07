using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.Core.Buyback;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the buyback check and the Janice key.
/// </summary>
public static partial class UiText
{
    public static string BuybackPage => "Buyback";
    public static string BuybackNote => T(
        "Geprüft werden Item-Tausch-Verträge an die Corp mit genau einem Janice-Link im Text. Grün heißt nur: Preis und Gruppen passen zum Appraisal. Inhalt und Ort prüft das Spiel beim Annehmen.",
        "Item exchanges to the corp with exactly one Janice link in their text are checked. Green only means price and groups fit the appraisal. The game checks content and location on accepting.");
    public static string BuybackOwnOnly => T(
        "Ohne Director-, Accountant- oder Junior-Accountant-Rolle siehst du nur die Verträge deiner eigenen Charaktere.",
        "Without a Director, Accountant or Junior Accountant role you only see your own characters' contracts.");
    public static string NoBuybackContracts => T("Keine passenden Verträge.", "No matching contracts.");
    public static string BuybackCheckNow => T("Appraisals prüfen", "Check appraisals");
    public static string BuybackShowClosed => T("Auch erledigte und abgelaufene", "Also finished and expired");
    public static string BuybackRules => T("Regel dieser Corp", "Rule of this corp");
    public static string BuybackPercent => T("Höchstens % von Jita Buy", "At most % of Jita buy");
    public static string BuybackAllowedGroups => T("Nur diese Gruppen (leer = alle)", "Only these groups (empty = all)");
    public static string BuybackBlockedGroups => T("Gesperrte Gruppen", "Blocked groups");
    public static string BuybackGroupsHint => T(
        "Gruppennamen englisch wie im Spiel, kommagetrennt, z. B. Mineral, Ice Product. Bekannt sind Gruppen von Items, die die App schon gesehen hat.",
        "Group names in English as in the game, comma separated, e.g. Mineral, Ice Product. Known are groups of items the app has already seen.");
    public static string BuybackRulesSaved => T("Regel gespeichert.", "Rule saved.");
    public static string BuybackPercentInvalid => T("Die Grenze muss über 0 und höchstens 100 % liegen, mit bis zu zwei Nachkommastellen.", "The limit must be above 0 and at most 100%, with up to two decimals.");
    public static string BuybackNoKey => T(
        "Kein Janice-Schlüssel hinterlegt: Die Preise bleiben ungeprüft. Den Schlüssel trägst du unter Einstellungen ein.",
        "No Janice key stored: prices stay unchecked. Enter the key under Settings.");
    public static string ColumnIssuer => T("Absender", "Issuer");
    public static string ColumnLocation => T("Ort", "Location");
    public static string ColumnExpires => T("Läuft ab", "Expires");
    public static string ColumnContractPrice => T("Vertragspreis", "Contract price");
    public static string ColumnAllowed => T("Erlaubt", "Allowed");
    public static string ColumnResult => T("Ergebnis", "Result");
    public static string ColumnIssues => T("Hinweise", "Notes");
    public static string OpenAppraisal => T("Appraisal öffnen", "Open appraisal");

    public static string JaniceKey => T("Janice-Schlüssel", "Janice key");
    public static string JaniceKeyHint => T(
        "Für die Buyback-Prüfung. Der Schlüssel wird nur für deinen Windows-Benutzer verschlüsselt auf diesem Rechner gespeichert und nur an Janice gesendet.",
        "For the buyback check. The key is stored encrypted for your Windows user on this machine only and is sent to Janice only.");
    public static string JaniceKeyStored => T("Schlüssel hinterlegt.", "Key stored.");
    public static string JaniceKeyMissing => T("Kein Schlüssel hinterlegt.", "No key stored.");
    public static string SaveKey => T("Schlüssel speichern", "Save key");
    public static string RemoveKey => T("Schlüssel entfernen", "Remove key");

    public static string BuybackOutcomeName(BuybackOutcome outcome)
    {
        return outcome switch
        {
            BuybackOutcome.Passed => T("passt", "fits"),
            BuybackOutcome.Failed => T("abweichend", "deviates"),
            _ => T("nicht prüfbar", "not checkable"),
        };
    }

    public static string BuybackIssueText(BuybackIssue issue)
    {
        return issue switch
        {
            BuybackIssue.NoAppraisalLink => T("kein Janice-Link", "no Janice link"),
            BuybackIssue.SeveralAppraisalLinks => T("mehrere Janice-Links", "several Janice links"),
            BuybackIssue.NoJaniceKey => T("kein Janice-Schlüssel", "no Janice key"),
            BuybackIssue.NotReadYet => T("noch nicht geprüft", "not checked yet"),
            BuybackIssue.AppraisalUnreadable => T("Appraisal nicht lesbar", "appraisal unreadable"),
            BuybackIssue.AppraisalExpired => T("Appraisal abgelaufen", "appraisal expired"),
            BuybackIssue.OtherMarket => T("nicht Jita", "not Jita"),
            BuybackIssue.PriceMissing => T("kein Preis", "no price"),
            BuybackIssue.PriceTooHigh => T("Preis zu hoch", "price too high"),
            BuybackIssue.ItemsUnknown => T("Inhalt noch nicht gelesen", "items not read yet"),
            BuybackIssue.GroupNotTaken => T("Gruppe nicht erlaubt", "group not allowed"),
            BuybackIssue.RequestsItems => T("verlangt Items", "asks for items"),
            _ => issue.ToString(),
        };
    }

    public static string BuybackChecked(int unreadable, int stillOpen)
    {
        var failed = unreadable > 0 ? T($" {unreadable} Appraisals waren nicht lesbar.", $" {unreadable} appraisals could not be read.") : "";
        var remaining = stillOpen > 0 ? T($" Noch {stillOpen} offen, bitte erneut prüfen.", $" {stillOpen} still open, please check again.") : "";

        return T("Prüfung abgeschlossen.", "Check finished.") + failed + remaining;
    }

    public static string BuybackAppraisalShare(decimal share)
    {
        return T($"Appraisal mit {PercentNumber(share)} %", $"appraisal at {PercentNumber(share)}%");
    }

    public static string UnknownGroups(IEnumerable<string> names)
    {
        var list = string.Join(", ", names);

        return T($"Unbekannte Gruppen: {list}", $"Unknown groups: {list}");
    }

    /// <summary>A share as a plain percent number for a form field, such as 90 or 92,5.</summary>
    public static string PercentNumber(decimal share)
    {
        return (share * 100m).ToString("0.##", UiLanguages.Culture(Language));
    }
}
