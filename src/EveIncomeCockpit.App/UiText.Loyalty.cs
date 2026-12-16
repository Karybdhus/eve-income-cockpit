using System.Globalization;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the LP store page.
/// </summary>
public static partial class UiText
{
    public static string LoyaltyStorePage => T("LP-Store", "LP store");
    public static string StoreProfit => T("LP-Store-Gewinn", "LP store profit");
    public static string StoreProfitNote => T(
        "Verkaufserlös der Store-Items nach Steuer und Gebühren minus Store-ISK und Rezeptkosten, Markt und Verträge zusammen. LP kosten nichts.",
        "Sale proceeds of store items after tax and fees minus store ISK and recipe cost, market and contracts together. LP cost nothing.");
    public static string StoreProfitHint => T(
        "Rezept-Items kosten ihren FIFO-Einkaufspreis. Gedroppte Rezept-Items kosten ihren Jita-Wert und zählen am Kauftag zugleich als Loot-Einkommen; Startbestand kostet nichts.",
        "Recipe items cost their FIFO purchase price. Dropped recipe items cost their Jita value and count as loot income on the purchase day as well; opening stock costs nothing.");
    public static string StoreLpSpent => T("LP ausgegeben", "LP spent");
    public static string StoreLpSpentNote => T("LP der erkannten Store-Käufe im Zeitraum, alle Corps.", "LP of the detected store purchases in the period, all corporations.");
    public static string StoreLpReceived => T("LP erhalten", "LP received");
    public static string StoreLpReceivedNote => T("Erhaltene LP aller Corps im Zeitraum. LP sind kein Einkommen.", "LP received from all corporations in the period. LP are no income.");
    public static string StoreIskPerLp => T("ISK pro LP", "ISK per LP");
    public static string StoreIskPerLpNote => T(
        "Gewinn der verkauften Store-Items geteilt durch die LP, die diese Stücke gekostet haben. Eine Kennzahl, kein Einkommen.",
        "Profit of the sold store items divided by the LP those units cost. A measure, no income.");
    public static string StoreLoyaltyHint => T(
        "CCP liefert nur den aktuellen LP-Stand je Corp. Erhalten ist der Anstieg zwischen zwei Syncs plus die LP der dazwischen erkannten Store-Käufe. LP-Tausch und LP-Übertragungen liefert ESI nicht: ein Rückgang ohne erkannten Kauf ist \"nicht zugeordnet\", nie ein Verlust und nie erhalten.",
        "CCP only gives the current LP balance per corporation. Received is the rise between two syncs plus the LP of the store purchases detected in between. ESI does not report LP exchanges or LP transfers: a drop without a detected purchase is \"unassigned\", never a loss and never received.");
    public static string StoreProfitCourse => T("LP-Store-Gewinn im Verlauf", "LP store profit over time");
    public static string LegendStoreProfit => T("Gewinn verkaufter Store-Items (Markt)", "Profit of sold store items (market)");
    public static string StoreCorporations => T("LP je Corporation", "LP per corporation");
    public static string StorePurchases => T("LP-Store-Käufe", "LP store purchases");
    public static string StorePurchasesHint => T(
        "Erkannt aus der Wallet-Buchung des Kaufs (ISK-Anteil), dem LP-Rückgang, dem neuen Item im Inventar und den Angeboten der Corp. Passt mehr als ein Angebot und entscheidet auch das Item nicht, bleibt der Kauf nicht zugeordnet: geraten wird nie.",
        "Detected from the purchase's wallet entry (ISK part), the LP drop, the new item in the assets and the corporation's offers. If more than one offer fits and the item does not decide either, the purchase stays unassigned: it is never guessed.");
    public static string StoreSales => T("Verkäufe von Store-Items", "Sales of store items");
    public static string NoStorePurchases => T("Keine LP-Store-Käufe in diesem Zeitraum erkannt.", "No LP store purchases detected in this period.");
    public static string NoStoreSales => T("Keine Store-Items in diesem Zeitraum verkauft.", "No store items sold in this period.");
    public static string NoLoyaltyBalances => T(
        "Noch kein LP-Stand gelesen. Aktiviere das Modul \"Loyalitätspunkte\" auf der Charakterseite; gezählt wird ab dem ersten Sync.",
        "No LP balance read yet. Enable the \"Loyalty points\" module on the characters page; counting starts with the first sync.");
    public static string ColumnStoreCorporation => T("Store-Corp", "Store corporation");
    public static string ColumnLp => "LP";
    public static string ColumnStoreIsk => T("Store (ISK)", "Store (ISK)");
    public static string ColumnRecipe => T("Rezept", "Recipe");
    public static string ColumnRecipeCost => T("Rezeptkosten (ISK)", "Recipe cost (ISK)");
    public static string ColumnAssigned => T("Zugeordnet", "Assigned");
    public static string ColumnReceived => T("Erhalten", "Received");
    public static string ColumnSpent => T("Ausgegeben", "Spent");
    public static string ColumnUnassigned => T("Nicht zugeordnet", "Unassigned");
    public static string ColumnCorporation => "Corporation";
    public static string ColumnBalanceNow => T("Stand jetzt", "Balance now");
    public static string ColumnIskPerLp => T("ISK/LP", "ISK/LP");
    public static string NoStoreSalesShort => T("keine Verkäufe", "no sales");
    public static string Yes => T("ja", "yes");
    public static string No => T("nein", "no");
    public static string NotAssigned => T("nicht zugeordnet", "unassigned");

    public static string CorporationNotFetched(long corporationId)
    {
        return T("Corp-Name nicht abgerufen (", "Corporation name not fetched (") + corporationId.ToString(CultureInfo.InvariantCulture) + ")";
    }

    public static string StoreLpReceivedDetail(long unassigned)
    {
        return unassigned == 0 ? "" : T($"{Quantity(unassigned)} LP nicht zugeordnet", $"{Quantity(unassigned)} LP unassigned");
    }

    public static string IskPerLp(decimal? value)
    {
        return value is { } known ? Isk(Math.Round(known, 2)) : NotFetched;
    }

    public static string TableIskPerLp(decimal? value)
    {
        return value is { } known ? TableIsk(Math.Round(known, 2)) : NotFetched;
    }
}
