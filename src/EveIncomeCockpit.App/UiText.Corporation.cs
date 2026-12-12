namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the corporation page.
/// </summary>
public static partial class UiText
{
    public static string CorporationPage => T("Corporation", "Corporation");
    public static string CorporationBalance => T("Corp-Guthaben", "Corp balance");
    public static string CorporationBalanceNote => T("Summe der sieben Wallet-Divisionen laut letztem Abruf.", "Sum of the seven wallet divisions according to the latest read.");
    public static string CorporationIncoming => T("Eingänge", "Incoming");
    public static string CorporationIncomingNote => T(
        "Geld, das im Zeitraum in die Corp floss, ohne Umbuchungen zwischen den eigenen Divisionen. Kein persönliches Einkommen.",
        "Money that flowed into the corp in the period, without transfers between its own divisions. Not personal income.");
    public static string CorporationOutgoing => T("Ausgänge", "Outgoing");
    public static string CorporationOutgoingNote => T("Geld, das im Zeitraum die Corp verließ, ohne interne Umbuchungen.", "Money that left the corp in the period, without internal transfers.");
    public static string CorporationNet => T("Saldo des Zeitraums", "Net of the period");
    public static string CorporationNetNote => T("Eingänge plus Ausgänge.", "Incoming plus outgoing.");
    public static string CorporationDivisions => T("Divisionen", "Divisions");
    public static string CorporationByType => T("Nach Buchungsart", "By entry type");
    public static string CorporationLatest => T("Journal (letzte 10)", "Journal (latest 10)");
    public static string CorporationCourse(Core.Income.BucketSize size)
    {
        return size switch
        {
            Core.Income.BucketSize.Hour => T("Saldo nach Stunden", "Net by hour"),
            Core.Income.BucketSize.Week => T("Saldo nach Wochen", "Net by week"),
            _ => T("Saldo nach Tagen", "Net by day"),
        };
    }
    public static string CorporationCourseLegend => T("Eingänge minus Ausgänge, ohne interne Umbuchungen", "Incoming minus outgoing, without internal transfers");
    public static string NoCorporation => T(
        "Keine Corporation lesbar. Aktiviere das Modul \"Corporation\" bei einem Charakter mit der Rolle Director, Accountant oder Junior Accountant; die Rollen werden bei jedem Sync neu geprüft.",
        "No corporation readable. Enable the \"Corporation\" module on a character with the Director, Accountant or Junior Accountant role; roles are checked again on every sync.");
    public static string NoCorporationEntries => T("Keine Buchungen im Zeitraum.", "No entries in this period.");

    public static string DivisionName(int division, string? name)
    {
        return name ?? (division == 1 ? T("Haupt-Wallet", "Master wallet") : T($"Division {division}", $"Division {division}"));
    }

    public static string CorporationGrantedBy(IReadOnlyList<string> characters)
    {
        ArgumentNullException.ThrowIfNull(characters);

        return T($"Zugriff über {string.Join(", ", characters)}", $"Access via {string.Join(", ", characters)}");
    }

    public static string InternalTransfers(decimal amount)
    {
        return amount > 0m ? T($"interne Umbuchungen {ShortIsk(amount)}", $"internal transfers {ShortIsk(amount)}") : "";
    }
}
