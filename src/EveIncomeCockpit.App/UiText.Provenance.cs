using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the origin page.
/// </summary>
public static partial class UiText
{
    public static string StockPage => T("Lager", "Stock");
    public static string OpeningStockValue => T("Startbestand", "Opening stock");
    public static string OpeningStockValueNote => T(
        "Alles, was vor Beginn der Historie schon da war und heute noch da ist, zum heutigen Preis. Bewertet einmal beim ersten Sync; ein Verkauf bringt nur die Differenz dazu als Gewinn oder Verlust.",
        "Everything owned before the history starts and still owned, at today's price. Valued once at the first sync; a sale only earns the difference to that value.");

    public static string OpeningDetail(decimal atStart, decimal today)
    {
        return T($"Beim ersten Sync {ShortIsk(atStart)} · Veränderung {ShortIsk(today - atStart)}", $"At first sync {ShortIsk(atStart)} · change {ShortIsk(today - atStart)}");
    }

    public static string PurchaseLots => T("Gekaufte Ware", "Bought goods");
    public static string PurchaseLotsNote => T("Einstand der noch vorhandenen Markt- und Vertragskäufe, Maklergebühr der Kauforder eingerechnet.", "Cost of market and contract purchases still owned, buy-order broker fee included.");

    public static string PurchaseDetail(decimal valueToday)
    {
        return T($"Heute wert {ShortIsk(valueToday)}", $"Worth {ShortIsk(valueToday)} today");
    }

    public static string ConfirmedDrops => T("Drops im Lager", "Drops in stock");
    public static string ConfirmedDropsNote => T(
        "Drops und Geschenke, die noch da sind, zum heutigen Preis. Einstand 0. Erkannt automatisch: seltene Module und Implantate, die ohne Kauf, Vertrag oder Startbestand auftauchen, und bei Handelscharakteren jede Ware, die ohne Kauf oder Übergabe von einem eigenen Charakter dazukommt. Direkttausche zwischen eigenen Charakteren nehmen die Herkunft mit.",
        "Drops and gifts still owned, at today's price. Cost 0. Detected automatically: rare modules and implants that appear without a purchase, contract or opening stock, and with trading characters any goods that arrive without a purchase or a handover from an own character. Direct trades between own characters carry the origin along.");

    public static string OwnProduction => T("Eigenproduktion", "Own production");
    public static string UnexplainedStock => T("Ohne Erklärung", "Unexplained");
    public static string UnexplainedStockNote => T(
        "Gegenstände, von denen heute mehr da ist als Startbestand, Käufe, Drops und Eigenproduktion (Industrie, Abbau, PI) erklären, etwa ein Geschenk. Was Charaktere außerhalb des Handels darüber hinaus halten und Event-Ware (SKINs, Kleidung, Sonderversionen, Filamente) zählen als Loot/Event: Event-Loot und Geschenke lassen sich nicht unterscheiden, beide kosten nichts.",
        "Items owned beyond what opening stock, purchases, drops and own production (industry, mining, PI) explain, such as a gift. What characters outside trading hold beyond that and event goods (SKINs, apparel, special editions, filaments) count as loot/event: event loot and gifts cannot be told apart, both cost nothing.");
    public static string RejectedDrops => T("Von eigenem Charakter", "From own character");
    public static string LatestDrops => T("Letzte 10 Drops und Geschenke", "Latest 10 drops and gifts");
    public static string TopDropSales => T("Top 10 Drop-Verkäufe", "Top 10 drop sales");
    public static string NoRejectedDrops => T(
        "Nichts. Kam etwas links von einem eigenen Charakter, lässt es sich über \"Herkunft …\" herausnehmen.",
        "Nothing. If something on the left came from an own character, \"Origin …\" takes it out.");
    public static string NoConfirmedDrops => T("Noch keine Drops erkannt.", "No drops detected yet.");
    public static string NoDropSales => T("Noch keine Verkäufe von Drops.", "No drop sales yet.");
    public static string DropOrigin => T("Herkunft …", "Origin …");
    public static string DropGift => T("Geschenk/Loot", "Gift/loot");
    public static string DropFromOwnCharacter => T("Von eigenem Charakter", "From own character");
    public static string DropBought => T("Gekauft", "Bought");
    public static string DropPricePlaceholder => T("Preis gesamt, z. B. 12,5m", "Total price, e.g. 12.5m");

    public static string DropBoughtFor(decimal total)
    {
        return T($"gekauft für {ShortIsk(total)}", $"bought for {ShortIsk(total)}");
    }
    public static string StockByOrigin => T("Bestand nach Herkunft", "Stock by origin");
    public static string AllOrigins => T("Alle Herkünfte", "All origins");
    public static string SearchItem => T("Gegenstand suchen", "Search item");
    public static string ColumnOrigin => T("Herkunft", "Origin");
    public static string ColumnCost => T("Einstand (ISK)", "Cost (ISK)");
    public static string ColumnFirstSeen => T("Zuerst gesehen", "First seen");

    public static string OriginSplit(StockRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        var parts = new List<string>();

        void Add(long quantity, string name)
        {
            if (quantity > 0)
            {
                parts.Add($"{Quantity(quantity)} {name}");
            }
        }

        Add(row.Opening, T("Start", "opening"));
        Add(row.Bought, T("gekauft", "bought"));
        Add(row.Dropped, T("Loot/Event", "loot/event"));
        Add(row.Produced, T("Eigenproduktion", "own production"));
        Add(row.Unexplained, T("ohne Erklärung", "unexplained"));

        return string.Join(" · ", parts);
    }

    public static string OriginName(LotOrigin origin)
    {
        return origin switch
        {
            LotOrigin.OpeningStock => T("Startbestand", "Opening stock"),
            LotOrigin.MarketPurchase => T("Marktkauf", "Market purchase"),
            LotOrigin.Drop => T("Drop", "Drop"),
            LotOrigin.Industry => T("Industrie", "Industry"),
            LotOrigin.Mining => T("Abbau", "Mining"),
            LotOrigin.LoyaltyStore => T("LP-Store", "LP store"),
            _ => T("Vertragskauf", "Contract purchase"),
        };
    }

    /// <summary>Stock without a full purchase basis (own production, drops, opening stock) has no cost to show.</summary>
    public static string NoCostBasis => "–";
}
