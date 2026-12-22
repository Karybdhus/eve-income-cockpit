using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the income page's views: everything mixed, only income, only expenses.
/// </summary>
public static partial class UiText
{
    public static string MixedView => T("Gemischt", "Mixed");
    public static string Expenses => T("Ausgaben", "Expenses");
    public static string AllIncome => T("Alle Einnahmen", "All income");
    public static string AllExpenses => T("Alle Ausgaben", "All expenses");
    public static string UnresolvedTile => T("Ungeklärt (nicht in der Summe)", "Unresolved (not in the total)");
    public static string CashFlowTitle => T("Geldfluss im Zeitraum", "Cash flow in the period");
    public static string CashFlowUnresolved => T("Ungeklärte Eingänge", "Unresolved receipts");
    public static string CashFlowNeutral => T("Übrige Buchungen", "Other bookings");
    public static string CashFlowBalance => T("Saldo", "Balance");

    public static string CashFlowHint => T(
        "Was wirklich in die Wallets kam und was hinausging, am Tag der Zahlung. Das ist kein Gewinn: Den zeigen die Kacheln unter „Gemischt“.\n\n"
        + "Kauforders zählen schon beim Einstellen als Ausgabe, denn EVE bucht das Geld dann ab und bei der Erfüllung nichts mehr. "
        + "Zurückgezahltes Geld wird wieder abgezogen. Offene Kauforders sind also enthalten.\n\n"
        + "Übrige Buchungen sind weder Einnahme noch Ausgabe: Transfers zwischen eigenen Charakteren, Vertragssicherheiten, Kredite "
        + "und was du als „keine Einnahme“ zugeordnet hast.\n\n"
        + "Ungeklärte Eingänge zählen erst, wenn du sie zugeordnet hast.",
        "What really came into the wallets and what left them, on the day of the payment. This is not profit: the tiles under \"Mixed\" show that.\n\n"
        + "Buy orders count as an expense when they are placed, because EVE takes the money then and books nothing when they fill. "
        + "Returned money is deducted again. Open buy orders are therefore included.\n\n"
        + "Other bookings are neither income nor expense: transfers between own characters, contract collateral, loans "
        + "and what you assigned as no income.\n\n"
        + "Unresolved receipts only count once you assign them.");

    public static string CashFlowGroupName(CashFlowGroup group)
    {
        return group switch
        {
            CashFlowGroup.MarketSales => T("Marktverkäufe", "Market sales"),
            CashFlowGroup.ContractSales => T("Vertragsverkäufe", "Contract sales"),
            CashFlowGroup.Ratting => "Ratting",
            CashFlowGroup.Incursions => "Incursions",
            CashFlowGroup.Rewards => T("Belohnungen und Versicherung", "Rewards and insurance"),
            CashFlowGroup.OtherIncome => T("Sonstige Einnahmen", "Other income"),
            CashFlowGroup.Purchases => T("Einkäufe", "Purchases"),
            CashFlowGroup.Fees => T("Maklergebühren", "Broker fees"),
            CashFlowGroup.Taxes => T("Steuern", "Taxes"),
            CashFlowGroup.Industry => T("Industrie", "Industry"),
            CashFlowGroup.PlanetaryIndustry => T("Planetare Industrie", "Planetary industry"),
            CashFlowGroup.CourierRewards => CourierCosts,
            CashFlowGroup.Skills => "Skills",
            CashFlowGroup.Donations => T("Spenden", "Donations"),
            CashFlowGroup.OtherExpenses => T("Sonstige Ausgaben", "Other expenses"),
            CashFlowGroup.Unresolved => T("Ungeklärt", "Unresolved"),
            CashFlowGroup.Neutral => CashFlowNeutral,
            _ => group.ToString(),
        };
    }
}
