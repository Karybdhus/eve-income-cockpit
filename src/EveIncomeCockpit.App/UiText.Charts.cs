using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App;

/// <summary>
/// Axis titles and legend entries of the charts.
/// </summary>
public static partial class UiText
{
    public static string ChartIsk => "ISK";
    public static string ChartMeasuredAt => T("Messzeitpunkt", "Measured at");

    /// <summary>A grid line value: like <see cref="ShortIsk"/>, but whole billions without a decimal (20 Mrd, 2,5 Mrd).</summary>
    public static string AxisIsk(decimal amount)
    {
        if (Math.Abs(amount) >= 1_000_000_000m && amount % 1_000_000_000m == 0m)
        {
            return (amount / 1_000_000_000m).ToString("N0", Localization.UiLanguages.Culture(Language)) + T(" Mrd", " bn");
        }

        // Ticks such as 1.5 million need their decimal, or two grid lines carry the same label.
        if (Math.Abs(amount) is >= 1_000_000m and < 1_000_000_000m && amount % 1_000_000m != 0m)
        {
            return (amount / 1_000_000m).ToString("0.#", Localization.UiLanguages.Culture(Language)) + T(" Mio", " M");
        }

        return ShortIsk(amount);
    }

    public static string ChartValueTitle(BucketSize size)
    {
        return size switch
        {
            BucketSize.Hour => T("ISK pro Stunde", "ISK per hour"),
            BucketSize.Week => T("ISK pro Woche", "ISK per week"),
            _ => T("ISK pro Tag", "ISK per day"),
        };
    }

    public static string ChartTimeTitle(BucketSize size, bool overSeveralDays)
    {
        return size switch
        {
            BucketSize.Hour when overSeveralDays => T("Tag und Stunde", "Day and hour"),
            BucketSize.Hour => T("Stunde", "Hour"),
            BucketSize.Week => T("Woche ab Montag", "Week from Monday"),
            _ => T("Tag", "Day"),
        };
    }

    public static string LegendMargin => T("Marge über Einkaufspreis", "Margin over price paid");
    public static string LegendSalesTax => T("Verkaufssteuer", "Sales tax");
    public static string LegendBrokerFees => T("Maklergebühren (Verkauftes, Preisänderungen)", "Broker fees (goods sold, price changes)");
    public static string LegendOpenListingFees => T("Einstellgebühren offener Ware", "Listing fees of open units");
    public static string LegendTradingProfit => T("Handelsgewinn (nach Gebühren)", "Trading profit (after fees)");
    public static string LegendNetBounties => T("Kopfgelder nach Steuer", "Bounties after tax");
    public static string LegendEss => T("ESS-Auszahlungen", "ESS payouts");
    public static string LegendLootSales => T("Lootverkäufe", "Loot sales");
    public static string LegendEscalationSales => T("Eskalationsverkäufe", "Escalation sales");
    public static string LegendMinedValue => T("Abgebauter Wert (Schätzung)", "Mined value (estimate)");
    public static string LegendCorporationSurplus => T("Mehr Eingänge als Ausgänge", "More in than out");
    public static string LegendCorporationDeficit => T("Mehr Ausgänge als Eingänge", "More out than in");
    public static string LegendSecuredWealth => T("Gesichertes Vermögen", "Secured wealth");
    public static string LegendPendingOrders => T("Dazu Sellorders", "Plus sell orders");
    public static string LegendNoMeasurement => T("Keine Messung dazwischen", "No measurement in between");
    public static string LegendNoData => T("Nicht abgerufen (nicht 0)", "Not fetched (not 0)");
    public static string LegendOpeningStock => T("Startbestand", "Opening stock");
    public static string LegendBought => T("Gekauft", "Bought");
    public static string LegendDropped => T("Loot/Event", "Loot/event");
    public static string LegendProduced => T("Eigene Produktion", "Own production");
    public static string LegendUnexplained => T("Ohne Erklärung", "Unexplained");
}
