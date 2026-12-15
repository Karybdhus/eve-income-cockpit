using EveIncomeCockpit.Core.Incursions;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the incursion page.
/// </summary>
public static partial class UiText
{
    public static string IncursionsPage => "Incursions";
    public static string IncursionNet => T("Auszahlungen netto", "Payouts net");
    public static string IncursionNetNote => T(
        "ISK-Auszahlungen von CONCORD für abgeschlossene Incursion-Sites nach Corp-Steuer, alle Charaktere zusammen.",
        "CONCORD's ISK payouts for finished incursion sites after corporation tax, all characters together.");
    public static string IncursionSites => T("Bezahlte Sites", "Sites paid");
    public static string IncursionSitesNote => T(
        "Jede Auszahlung an einen Charakter zählt als eine Site; fliegen zwei eigene Charaktere mit, zählt die Site doppelt.",
        "Every payout to a character counts as one site; with two own characters in the fleet the site counts twice.");
    public static string IncursionLoyalty => T("CONCORD-LP erhalten", "CONCORD LP received");
    public static string IncursionLoyaltyNote => T(
        "Anstieg des CONCORD-LP-Stands zwischen zwei Syncs. Ausgegebene LP zählen nicht; LP, die zwischen zwei Syncs verdient und ausgegeben wurden, fehlen. LP sind kein Einkommen: ISK werden sie erst beim Verkauf.",
        "Rise of the CONCORD LP balance between two syncs. Spent LP do not count; LP earned and spent between two syncs are missing. LP are no income: they turn into ISK only on sale.");
    public static string IncursionPerHour => T("ISK pro Stunde", "ISK per hour");
    public static string IncursionPerHourNote => T(
        "Aus Sessions: Auszahlungen weniger als 30 Minuten auseinander gehören zu einer Session. Durchschnittliche Auszahlung je Site geteilt durch die durchschnittliche Zeit zwischen zwei Sites; Sessions mit nur einer Site haben keinen Wert.",
        "From sessions: payouts less than 30 minutes apart belong to one session. Average payout per site over the average time between two sites; sessions with one site only have no value.");
    public static string IncursionCourse => T("Auszahlungen nach Tagen", "Payouts by day");
    public static string LegendIncursionNet => T("Auszahlungen netto", "Payouts net");
    public static string IncursionLoyaltyCourse => T("CONCORD-LP nach Tagen", "CONCORD LP by day");
    public static string LegendIncursionLoyalty => T("Erhaltene LP (kein Einkommen)", "LP received (no income)");
    public static string ChartLoyaltyPerDay => T("LP pro Tag", "LP per day");
    public static string IncursionPayouts => T("Incursion-Auszahlungen", "Incursion payouts");
    public static string NoIncursionPayouts => T("Keine Incursion-Auszahlungen in diesem Zeitraum.", "No incursion payouts in this period.");
    public static string NoLoyaltyInPeriod => T("In diesem Zeitraum kein Anstieg der CONCORD-LP.", "No rise of the CONCORD LP in this period.");
    public static string NoLoyaltyRead => T(
        "Noch kein LP-Stand gelesen. Aktiviere das Modul \"Incursions\" auf der Charakterseite und gib die Berechtigung frei; gezählt wird ab dem ersten Sync.",
        "No LP balance read yet. Enable the \"Incursions\" module on the characters page and grant the permission; counting starts with the first sync.");
    public static string ColumnGross => T("Brutto", "Gross");
    public static string ColumnTax => T("Steuer", "Tax");
    public static string ColumnNet => T("Netto", "Net");
    public static string ColumnSiteType => T("Site-Typ (abgeleitet)", "Site type (derived)");

    public static string IncursionNetDetail(decimal gross, decimal tax)
    {
        return T($"brutto {ShortIsk(gross)} · Steuer {ShortIsk(tax)}", $"gross {ShortIsk(gross)} · tax {ShortIsk(tax)}");
    }

    public static string IncursionSessionsDetail(int sessions)
    {
        return T($"in {sessions} Sessions", $"in {sessions} sessions");
    }

    public static string IncursionRatedDetail(int rated, int sessions)
    {
        return T($"aus {rated} von {sessions} Sessions", $"from {rated} of {sessions} sessions");
    }

    public static string LoyaltyBalanceDetail(long balance)
    {
        return T($"Stand jetzt {Quantity(balance)} LP · kein Einkommen", $"balance now {Quantity(balance)} LP · no income");
    }

    public static string IncursionSiteName(IncursionSite? site)
    {
        if (site is null)
        {
            return "";
        }

        var space = site.Space == IncursionSpace.HighSec ? T("Hochsicherheit", "high-sec") : T("Low-/Nullsec", "low/null-sec");
        var kind = site.Kind switch
        {
            IncursionSiteKind.Staging => "Staging",
            IncursionSiteKind.Vanguard => "Vanguard",
            IncursionSiteKind.Assault => "Assault",
            IncursionSiteKind.Headquarters => "Headquarters",
            _ => "Mothership",
        };

        return $"{kind} ({space})";
    }
}
