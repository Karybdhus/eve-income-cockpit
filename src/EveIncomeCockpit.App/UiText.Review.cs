using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the "to review" footer, its sheet and the assignment popup.
/// </summary>
public static partial class UiText
{
    public static string ReviewOpenItems => T("Offen", "Open");
    public static string ReviewDecided => T("Zugewiesen", "Assigned");
    public static string ReviewHint => T(
        "Eingänge ohne sicheren Beleg. Sie zählen nicht als Einnahme, bis du sie zuweist. Zuweisungen bleiben bei neuen Syncs erhalten und lassen sich rückgängig machen.",
        "Incoming payments without solid evidence. They do not count as income until you assign them. Assignments survive new syncs and can be undone.");
    public static string ReviewNothingOpen => T("Nichts offen.", "Nothing open.");
    public static string AssignQuestion => T("Was ist diese Zahlung?", "What is this payment?");
    public static string AssignNotIncome => T("Kein Einkommen", "Not income");
    public static string AssignAsIncome => T("Einkommen in Kategorie", "Income in category");
    public static string Undo => T("Rückgängig", "Undo");
    public static string Close => T("Schließen", "Close");

    public static string ReviewSummary(int count, decimal total)
    {
        return count == 0
            ? T("Zu prüfen · nichts offen", "To review · nothing open")
            : T($"Zu prüfen · {count} Zahlungen · {Isk(total)}", $"To review · {count} payments · {Isk(total)}");
    }

    public static string AssignmentName(AssignmentKind kind)
    {
        return kind switch
        {
            AssignmentKind.LoanReceived => T("Kredit erhalten", "Loan received"),
            AssignmentKind.LoanRepayment => T("Kredit-Rückzahlung", "Loan repayment"),
            AssignmentKind.InternalTransfer => T("Eigener Alt (intern)", "Own alt (internal)"),
            AssignmentKind.Gift => T("Geschenk", "Gift"),
            AssignmentKind.Income => T("Einkommen", "Income"),
            AssignmentKind.ShipReplacement => T("SRP (Schiffsersatz)", "SRP (ship replacement)"),
            AssignmentKind.EscalationSale => T("Eskalation-Verkauf (Ratting)", "Escalation sale (ratting)"),
            _ => T("Ignorieren", "Ignore"),
        };
    }
}
