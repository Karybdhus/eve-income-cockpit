using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the origin page.
/// </summary>
public static partial class UiText
{
    public static string Provenance => T("Herkunft", "Origin");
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

    public static string ConfirmedDrops => T("Bestätigte Drops", "Confirmed drops");
    public static string ConfirmedDropsNote => T("Bestätigte Drops, die noch da sind, zum heutigen Preis. Einstand 0.", "Confirmed drops still owned, at today's price. Cost 0.");

    public static string OpenDropsDetail(int open)
    {
        return T($"{open} mögliche Drops warten auf Entscheidung", $"{open} possible drops wait for a decision");
    }

    public static string UnexplainedStock => T("Ohne Erklärung", "Unexplained");
    public static string UnexplainedStockNote => T(
        "Gegenstände, von denen heute mehr da ist als Startbestand, Käufe und Drops erklären (Industrie, Mining, unbestätigter Drop, gemischter Vertrag).",
        "Items owned beyond what opening stock, purchases and drops explain (industry, mining, an unconfirmed drop, a mixed contract).");
    public static string PossibleDrops => T("Mögliche Drops", "Possible drops");
    public static string LatestDrops => T("Letzte 10 Drops", "Latest 10 drops");
    public static string TopDropSales => T("Top 10 Drop-Verkäufe", "Top 10 drop sales");
    public static string NoDrops => T("Keine unerklärten seltenen Items gefunden.", "No unexplained rare items found.");
    public static string NoConfirmedDrops => T("Noch keine bestätigten Drops.", "No confirmed drops yet.");
    public static string NoDropSales => T("Noch keine Verkäufe von Drops.", "No drop sales yet.");
    public static string ConfirmDrop => T("Ist Drop", "Is a drop");
    public static string RejectDrop => T("Kein Drop", "No drop");
    public static string StockByOrigin => T("Bestand nach Herkunft", "Stock by origin");
    public static string AllOrigins => T("Alle Herkünfte", "All origins");
    public static string SearchItem => T("Gegenstand suchen", "Search item");
    public static string ColumnOrigin => T("Herkunft", "Origin");
    public static string ColumnCost => T("Einstand", "Cost");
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
        Add(row.Dropped, T("Drop", "drop"));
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
            _ => T("Vertragskauf", "Contract purchase"),
        };
    }
}
