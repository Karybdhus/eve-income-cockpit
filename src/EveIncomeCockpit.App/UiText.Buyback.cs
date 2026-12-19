using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.Core.Buyback;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the buyback check and the Janice key.
/// </summary>
public static partial class UiText
{
    public static string BuybackPage => "Buyback";
    public static string UnknownCharacter => T("Charakter unbekannt", "Unknown character");
    public static string UnknownCorporation => T("Corporation unbekannt", "Unknown corporation");

    /// <summary>A place without a name: a structure the user cannot dock at, or a station not looked up yet.</summary>
    public static string UnnamedPlace(long locationId)
    {
        return Core.Assets.AssetLocations.IsStructure(locationId)
            ? T("Struktur unbekannt", "Unknown structure")
            : T("Station unbekannt", "Unknown station");
    }
    public static string BuybackNote => T(
        "Geprüft werden alle Item-Tausch-Verträge an die Corp. Ist das Janice-Appraisal aus dem Link gelesen, gilt dessen Jita-Buy-Wert. Grün heißt nur: Preis und Gruppen passen. Inhalt und Ort prüft das Spiel beim Annehmen.",
        "All item exchanges to the corp are checked. Once the Janice appraisal from the link is read, its Jita buy value counts. Green only means price and groups fit. The game checks content and location on accepting.");
    public static string BuybackOwnCheckNote => T(
        "Ohne gelesenes Appraisal rechnet die App selbst mit den aktuellen Jita-Buy-Orders. Nachteile: Es zählen die Preise beim letzten Sync, nicht die beim Erstellen des Appraisals. Items ohne Buy-Order in Jita bleiben nicht prüfbar. Deshalb gibt es eine Toleranz. Mit Janice-Schlüssel und gelesenem Appraisal hat Janice Vorrang.",
        "Without a read appraisal the app values the items itself at the current Jita buy orders. Drawbacks: prices from the last sync count, not those at appraisal time. Items without a buy order in Jita stay not checkable. That is why there is a tolerance. With a Janice key and a read appraisal, Janice takes precedence.");
    public static string BuybackOwnOnly => T(
        "Ohne Director-, Accountant- oder Junior-Accountant-Rolle siehst du nur die Verträge deiner eigenen Charaktere.",
        "Without a Director, Accountant or Junior Accountant role you only see your own characters' contracts.");
    public static string SelectBuybackContract => T("Vertrag in der Liste wählen, um Inhalt und Appraisal zu sehen.", "Choose a contract in the list to see its items and appraisal.");
    public static string NoBuybackContracts => T("Keine passenden Verträge.", "No matching contracts.");
    public static string BuybackCheckNow => T("Appraisals prüfen", "Check appraisals");
    public static string BuybackShowClosed => T("Auch erledigte und abgelaufene", "Also finished and expired");
    public static string BuybackRules => T("Regel dieser Corp", "Rule of this corp");
    public static string BuybackPercent => T("Höchstens % von Jita Buy", "At most % of Jita buy");
    public static string BuybackTolerance => T("Toleranz in % (nur eigene Prüfung)", "Tolerance in % (own check only)");
    public static string BuybackToleranceInvalid => T("Die Toleranz muss zwischen 0 und 20 % liegen, mit bis zu zwei Nachkommastellen.", "The tolerance must be between 0 and 20%, with up to two decimals.");
    public static string ColumnBasis => T("Grundlage", "Basis");
    public static string BuybackAllowedGroups => T("Erlaubte Gruppen", "Allowed groups");
    public static string BuybackBlockedGroups => T("Gesperrte Gruppen", "Blocked groups");
    public static string AllGroups => T("alle, die nicht gesperrt sind", "all that are not blocked");
    public static string NoGroups => T("keine", "none");
    public static string PickGroups => T("Gruppen auswählen …", "Choose groups …");
    public static string GroupPickerTitle => T("Item-Gruppen", "Item groups");
    public static string GroupPickerHint => T(
        "Sind Gruppen erlaubt, nimmt die Corp nur diese. Gesperrte Gruppen fallen immer durch. Angeboten werden alle Item-Gruppen des Spiels.",
        "If groups are allowed, the corp takes only those. Blocked groups always fail. All item groups of the game are offered.");
    public static string GroupSearch => T("Gruppe suchen …", "Search group …");
    public static string GroupAllowed => T("erlaubt", "allowed");
    public static string GroupBlocked => T("gesperrt", "blocked");
    public static string NoKnownGroups => T("Noch keine Gruppen bekannt. Sie kommen mit dem nächsten Sync.", "No groups known yet. They come with the next sync.");
    public static string ApplyChoice => T("Übernehmen", "Apply");
    public static string CancelChoice => T("Abbrechen", "Cancel");
    public static string BuybackRulesUnsaved => T("Geändert, noch nicht gespeichert.", "Changed, not saved yet.");
    public static string BuybackRulesSaved => T("Regel gespeichert.", "Rule saved.");
    public static string BuybackPercentInvalid => T("Die Grenze muss über 0 und höchstens 100 % liegen, mit bis zu zwei Nachkommastellen.", "The limit must be above 0 and at most 100%, with up to two decimals.");
    public static string BuybackNoKey => T(
        "Kein Janice-Schlüssel hinterlegt: Geprüft wird nur gegen die aktuellen Jita-Preise. Den Schlüssel trägst du unter Einstellungen ein.",
        "No Janice key stored: only the current Jita prices are checked against. Enter the key under Settings.");
    public static string ColumnIssuer => T("Absender", "Issuer");
    public static string ColumnLocation => T("Ort", "Location");
    public static string ColumnExpires => T("Läuft ab", "Expires");
    public static string ColumnContractPrice => T("Vertragspreis (ISK)", "Contract price (ISK)");
    public static string ColumnResult => T("Ergebnis", "Result");
    public static string ColumnIssues => T("Hinweise", "Notes");
    public static string OpenAppraisal => T("Öffnen", "Open");
    public static string BuybackChecking => T("Appraisals werden gelesen …", "Reading appraisals …");

    public static string JaniceKey => T("Janice-Schlüssel", "Janice key");
    // Windows encrypts for the user account; elsewhere a key file only the user can read protects it.
    public static string JaniceKeyHint => OperatingSystem.IsWindows()
        ? T(
            "Für die Buyback-Prüfung. Der Schlüssel wird nur für deinen Windows-Benutzer verschlüsselt auf diesem Rechner gespeichert und nur an Janice gesendet.",
            "For the buyback check. The key is stored encrypted for your Windows user on this machine only and is sent to Janice only.")
        : T(
            "Für die Buyback-Prüfung. Der Schlüssel wird verschlüsselt auf diesem Rechner gespeichert, mit einer Schlüsseldatei, die nur dein Benutzer lesen kann, und nur an Janice gesendet.",
            "For the buyback check. The key is stored encrypted on this machine, with a key file only your user can read, and is sent to Janice only.");
    public static string JaniceKeyStored => T("Schlüssel hinterlegt.", "Key stored.");
    public static string JaniceKeyMissing => T("Kein Schlüssel hinterlegt.", "No key stored.");
    public static string SaveKey => T("Schlüssel speichern", "Save key");
    public static string RemoveKey => T("Schlüssel entfernen", "Remove key");

    public static string BuybackJitaPricesAt(DateTimeOffset observedAt)
    {
        return T($"Älteste genutzte Jita-Preise: {DateTime(observedAt)}", $"Oldest Jita prices used: {DateTime(observedAt)}");
    }

    public static string BuybackBasisName(BuybackBasis basis)
    {
        return basis == BuybackBasis.JanicePrices ? "Janice" : T("Jita Buy jetzt", "Jita buy now");
    }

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
            BuybackIssue.JitaPriceUnknown => T("Item ohne Jita-Buy-Preis", "item without Jita buy price"),
            BuybackIssue.GroupNotTaken => T("Gruppe nicht erlaubt", "group not allowed"),
            BuybackIssue.RequestsItems => T("verlangt Items", "asks for items"),
            _ => issue.ToString(),
        };
    }

    public static string BuybackChecked(int unreadable, int stillOpen)
    {
        var failed = unreadable > 0 ? T($" {unreadable} Appraisals waren nicht lesbar.", $" {unreadable} appraisals could not be read.") : "";
        var remaining = stillOpen > 0 ? T($" Noch {stillOpen} offen.", $" {stillOpen} still open.") : "";

        return T("Prüfung abgeschlossen.", "Check finished.") + failed + remaining;
    }

    public static string BuybackPriceAbove(decimal allowed)
    {
        return T($"Preis über erlaubten {TableIsk(allowed)}", $"price above the allowed {TableIsk(allowed)}");
    }

    public static string BuybackAppraisalShare(decimal share)
    {
        return T($"Appraisal mit {PercentNumber(share)} %", $"appraisal at {PercentNumber(share)}%");
    }

    /// <summary>A share as a plain percent number for a form field, such as 90 or 92,5.</summary>
    public static string PercentNumber(decimal share)
    {
        return (share * 100m).ToString("0.##", UiLanguages.Culture(Language));
    }
}
