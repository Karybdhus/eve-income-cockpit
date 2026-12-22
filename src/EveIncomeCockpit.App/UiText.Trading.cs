using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the trading page.
/// </summary>
public static partial class UiText
{
    public static string TradeProfit => T("Handelsgewinn", "Trading profit");
    public static string TradeProfitNote => T(
        "Gewinn der Verkäufe nach Verkaufssteuer und Einstand, minus laufende Gebühren (Einstellgebühren noch nicht gehandelter Ware und Preisänderungen, abzüglich GM-Erstattungen). Nur gekaufte Ware zählt: Drops sind Loot, Startbestand ist eine eigene Einnahmeart, eigene Produktion zählt nach Item-Typ.",
        "Profit of the sales after sales tax and cost basis, minus running fees (listing fees of units not traded yet and price changes, less GM refunds). Only bought goods count: drops are loot, opening stock is its own income type, own production counts by item type.");

    public static string TradeProfitDetail(TradingBalance balance, decimal other)
    {
        ArgumentNullException.ThrowIfNull(balance);

        var opening = balance.ProfitFromOpeningStock != 0m ? OpeningStockApart(balance.ProfitFromOpeningStock) + Environment.NewLine : "";
        var contracts = other != 0m ? T($" · Verträge und Zuordnungen {ShortIsk(other)}", $" · contracts and assignments {ShortIsk(other)}") : "";

        return opening + T(
            $"Verkäufe {ShortIsk(balance.TradeSalesProfit)} · laufende Gebühren {ShortIsk(balance.BrokerFees)}{RefundNote(balance)}{contracts}",
            $"Sales {ShortIsk(balance.TradeSalesProfit)} · running fees {ShortIsk(balance.BrokerFees)}{RefundNote(balance)}{contracts}");
    }

    // Names a GM refund inside the running fees, so a fee that seems to vanish is explained.
    private static string RefundNote(TradingBalance balance)
    {
        return balance.RefundedFees > 0m
            ? T($" (darin GM-Erstattung {ShortIsk(balance.RefundedFees)})", $" (incl. GM refund {ShortIsk(balance.RefundedFees)})")
            : "";
    }

    /// <summary>Names the opening stock sales that are not part of the trading profit.</summary>
    public static string OpeningStockApart(decimal proceeds)
    {
        return T(
            $"nicht enthalten: Startbestand-Verkäufe {ShortIsk(proceeds)} (eigene Einnahmeart)",
            $"not included: opening stock sales {ShortIsk(proceeds)} (own income type)");
    }

    public static string MarketRevenue => T("Marktumsatz", "Market revenue");
    public static string MarketRevenueNote => T(
        "Alle Marktverkäufe an fremde Käufer, brutto, nach Herkunft der verkauften Ware.",
        "All market sales to other players, gross, by origin of the goods sold.");

    public static string RevenueDetail(TradingBalance balance)
    {
        ArgumentNullException.ThrowIfNull(balance);

        decimal Of(SaleKind kind) => balance.RevenueByKind.GetValueOrDefault(kind);

        return T(
            $"Handel {ShortIsk(Of(SaleKind.Trade) + Of(SaleKind.Mixed))} · Startbestand {ShortIsk(Of(SaleKind.OpeningStock))} · Drops {ShortIsk(Of(SaleKind.Drop))} · Industrie {ShortIsk(Of(SaleKind.Industry))} · LP-Store {ShortIsk(Of(SaleKind.LoyaltyStore))} · eigene Produktion {ShortIsk(Of(SaleKind.OwnProduction))} · Weiterverkauf {ShortIsk(Of(SaleKind.Resale))} · ohne Einstand {ShortIsk(Of(SaleKind.UnknownBasis))}",
            $"Trade {ShortIsk(Of(SaleKind.Trade) + Of(SaleKind.Mixed))} · opening stock {ShortIsk(Of(SaleKind.OpeningStock))} · drops {ShortIsk(Of(SaleKind.Drop))} · industry {ShortIsk(Of(SaleKind.Industry))} · LP store {ShortIsk(Of(SaleKind.LoyaltyStore))} · own production {ShortIsk(Of(SaleKind.OwnProduction))} · resale {ShortIsk(Of(SaleKind.Resale))} · no cost basis {ShortIsk(Of(SaleKind.UnknownBasis))}");
    }

    public static string TradingFees => T("Gebühren", "Fees");
    public static string TradingFeesNote => T(
        "Verkaufssteuer und Erstgebühr der gekauften Ware (nicht von Startbestand, Drops und eigener Produktion), laufende Gebühren (Einstellgebühren noch nicht gehandelter Ware und Preisänderungen) samt SCC-Aufschlag, abzüglich GM-Erstattungen. Kurierlöhne zählen nicht zum Handel, sondern mindern das Gesamteinkommen. Die Erstgebühr von Kauforders steckt im Einkaufspreis.",
        "Sales tax and listing fee of bought goods (not of opening stock, drops or own production), running fees (listing fees of units not traded yet and price changes) including the SCC surcharge, less GM refunds. Courier rewards are no trading cost; they reduce the overall income. The listing fee of buy orders is part of the purchase price.");

    public static string TradingFeesDetail(TradingBalance balance)
    {
        ArgumentNullException.ThrowIfNull(balance);

        var opening = balance.NonTradeCosts != 0m
            ? T($" · nicht gehandelte Ware {ShortIsk(balance.NonTradeCosts)} (nicht enthalten)", $" · goods not traded {ShortIsk(balance.NonTradeCosts)} (not included)")
            : "";

        return T(
            $"Steuer {ShortIsk(balance.SalesTax)} · Erstgebühr {ShortIsk(balance.ListingFees)} · laufend {ShortIsk(balance.BrokerFees)}{RefundNote(balance)}{opening}",
            $"Tax {ShortIsk(balance.SalesTax)} · listing {ShortIsk(balance.ListingFees)} · running {ShortIsk(balance.BrokerFees)}{RefundNote(balance)}{opening}");
    }

    public static string TiedCapital => T("Gebundenes Kapital", "Tied capital");
    public static string TiedCapitalNote => T(
        "Heute: ISK in Kauforders plus gekaufte Ware (Hangar und Verkaufsorders) zum Einstand. Startbestand zählt nicht.",
        "Today: ISK in buy orders plus bought goods (hangar and sell orders) at cost. Opening stock does not count.");

    public static string CapitalDetail(decimal? roi, decimal? turnover)
    {
        var roiText = roi is { } value ? Percent(value) : NotFetched;
        var turnoverText = turnover is { } times ? times.ToString("N1", Localization.UiLanguages.Culture(Language)) + "×" : NotFetched;

        return T($"Rendite {roiText} · Umschlag {turnoverText} im Zeitraum", $"Return {roiText} · turnover {turnoverText} in the period");
    }

    public static string CourseBy(Core.Income.BucketSize size)
    {
        return size switch
        {
            Core.Income.BucketSize.Hour => T("Verlauf nach Stunden", "Course by hour"),
            Core.Income.BucketSize.Week => T("Verlauf nach Wochen", "Course by week"),
            _ => T("Verlauf nach Tagen", "Course by day"),
        };
    }
    public static string TopItems => T("Top 10 nach Gewinn", "Top 10 by profit");
    public static string FlopItems => T("Flop 10 nach Gewinn", "Bottom 10 by profit");
    public static string NoProfitItems => T("Keine Verkäufe mit bekanntem Gewinn.", "No sales with a known profit.");
    public static string SalesTitle => T("Verkäufe und Gebühren", "Sales and fees");
    public static string SalesByTime => T("Nach Zeit", "By time");
    public static string SalesGroupedByItem => T("Nach Gegenstand", "By item");

    public static string SalesWithUnknownProfit(int count, decimal revenue)
    {
        return T(
            $"{count} Verkäufe ({ShortIsk(revenue)} Umsatz) ohne bekannten Einstand oder zuordenbare Verkaufssteuer: ihr Gewinn bleibt offen und fehlt im Handelsgewinn.",
            $"{count} sales ({ShortIsk(revenue)} revenue) without a known cost basis or linkable sales tax: their profit stays open and is missing from the trading profit.");
    }

    public static string NoSales => T("Keine Marktverkäufe im Zeitraum.", "No market sales in this period.");
    public static string ColumnRevenue => T("Umsatz (ISK)", "Revenue (ISK)");
    // Sale price minus purchase price plus fees is the profit, so a row can be read without working out the gap.
    public static string ColumnPurchasePrice => T("Einkaufspreis (ISK)", "Purchase price (ISK)");
    public static string ColumnSalePrice => T("Verkaufspreis (ISK)", "Sale price (ISK)");
    public static string ColumnFees => T("Gebühren (ISK)", "Fees (ISK)");

    /// <summary>What sold units cost; units nobody paid for say so instead of 0, an unknown basis stays "not fetched".</summary>
    public static string PurchaseCost(decimal? cost, bool nothingAcquired, bool partial = false)
    {
        if (nothingAcquired)
        {
            return NotBought;
        }

        return cost is { } value ? TableIsk(value) + (partial ? PartialMark : "") : NotFetched;
    }
    public static string NotBought => T("kein Kauf", "not bought");
    public static string ColumnProfit => T("Gewinn (ISK)", "Profit (ISK)");
    public static string ColumnMarkupPercent => T("Gewinnmarge (%)", "Profit margin (%)");

    /// <summary>Items sold without any price paid (found goods, opening stock) have no markup.</summary>
    public static string NoMarkup => "–";

    /// <summary>
    /// A markup for the narrow ranking column, whose head names the percent sign: beyond 9,999 % the exact figure says
    /// nothing more and would not fit. A loss cannot go much below -100 %.
    /// </summary>
    public static string CappedTablePercent(decimal share)
    {
        return share >= 100m ? T("> 9.999", "> 9,999") : TablePercent(share);
    }
    public static string PartialMark => T(" (teils)", " (partly)");

    /// <summary>
    /// Units without a receipt are named by their goods kind: hacking finds, salvage and loot were found, not made.
    /// Mined, harvested and planetary goods and everything else stay own production.
    /// </summary>
    public static string SaleKindName(SaleKind kind, IncomeCategory? goodsKind = null)
    {
        if (kind == SaleKind.OwnProduction && goodsKind is IncomeCategory.Hacking or IncomeCategory.Salvage or IncomeCategory.Loot)
        {
            return CategoryName(goodsKind.Value);
        }

        return kind switch
        {
            SaleKind.Trade => T("Handel", "Trade"),
            SaleKind.OpeningStock => T("Startbestand", "Opening stock"),
            SaleKind.Drop => T("Drop", "Drop"),
            SaleKind.Industry => T("Industrie", "Industry"),
            SaleKind.LoyaltyStore => T("LP-Store", "LP store"),
            SaleKind.Mixed => T("gemischt", "mixed"),
            SaleKind.OwnProduction => T("eigene Produktion", "own production"),
            SaleKind.Resale => T("Weiterverkauf", "resale"),
            _ => T("ohne Einstand", "no cost basis"),
        };
    }

    public static string Day(DateOnly day)
    {
        return day.ToString("d", Localization.UiLanguages.Culture(Language));
    }

    public static string Hour(DateTime start)
    {
        return start.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
    }


    /// <summary>Compact ISK for lines of several figures: 33,6 Mrd, 450 Mio, 12 Tsd.</summary>
    public static string ShortIsk(decimal amount)
    {
        var culture = Localization.UiLanguages.Culture(Language);
        var size = Math.Abs(amount);

        return size switch
        {
            >= 1_000_000_000m => (amount / 1_000_000_000m).ToString("N1", culture) + T(" Mrd", " bn"),
            >= 1_000_000m => (amount / 1_000_000m).ToString("N0", culture) + T(" Mio", " M"),
            >= 1_000m => (amount / 1_000m).ToString("N0", culture) + T(" Tsd", " k"),
            _ => amount.ToString("N0", culture),
        };
    }
}
