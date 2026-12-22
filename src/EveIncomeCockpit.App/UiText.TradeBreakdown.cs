using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the trading profit sum, the fee list and the choice of one chart column.
/// </summary>
public static partial class UiText
{
    public static string BreakdownTitle => T("So entsteht der Handelsgewinn", "How the trading profit comes about");
    public static string BreakdownHint => T(
        "Links die Verkäufe gekaufter Ware, rechts die Gebühren, die am Tag der Zahlung zählen. Wird offene Ware später gehandelt, wandert ihr Anteil der Einstellgebühr zum Verkauf oder in den Einkaufspreis, und der Tag der Zahlung sieht nachträglich besser aus.",
        "On the left the sales of bought goods, on the right the fees that count on the day they were paid. When open units are traded later, their share of the listing fee moves to the sale or into the purchase price, and the day of payment looks better in hindsight.");

    public static string BreakdownRevenue => T("Umsatz der Verkäufe", "Revenue of the sales");
    public static string BreakdownPurchaseCost => T("Einkaufspreis der verkauften Ware", "Purchase price of the goods sold");
    public static string BreakdownSalesTax => T("Verkaufssteuer", "Sales tax");
    public static string BreakdownSoldListingFees => T("Einstellgebühr der verkauften Stücke", "Listing fee of the units sold");
    public static string BreakdownSalesProfit => T("Gewinn der Verkäufe", "Profit of the sales");
    public static string BreakdownOpenSellFees => T("Neue Verkaufsorders: Einstellgebühr noch nicht verkaufter Stücke", "New sell orders: listing fee of units not sold yet");
    public static string BreakdownOpenBuyFees => T("Neue Kauforders: Einstellgebühr noch nicht gekaufter Stücke", "New buy orders: listing fee of units not bought yet");
    public static string BreakdownPriceChanges => T("Preisänderungen", "Price changes");
    public static string BreakdownUnknownFees => T("Gebühren ohne erkennbare Order", "Fees without a known order");
    public static string BreakdownRefunds => T("GM-Erstattungen", "GM refunds");
    public static string BreakdownContracts => T("Verträge und Zuordnungen", "Contracts and assignments");

    public static string ColumnFeeOccasion => T("Anlass", "Reason");
    public static string ColumnOrderQuantity => T("Ordermenge", "Order size");
    public static string ColumnFeePaid => T("Bezahlt (ISK)", "Paid (ISK)");
    public static string ColumnFeeRunning => T("Davon laufend (ISK)", "Of it running (ISK)");
    public static string UnknownOrder => T("Order unbekannt", "Order unknown");

    public static string FeeOccasion(OrderFeeKind? kind)
    {
        return kind switch
        {
            OrderFeeKind.NewSellOrder => T("Neue Verkaufsorder", "New sell order"),
            OrderFeeKind.NewBuyOrder => T("Neue Kauforder", "New buy order"),
            OrderFeeKind.PriceChange => T("Preisänderung", "Price change"),
            OrderFeeKind.Unknown => T("Unbekannt", "Unknown"),
            _ => T("GM-Erstattung", "GM refund"),
        };
    }

    /// <summary>The button that names the chosen chart column and shows the whole period again.</summary>
    public static string OnlySlot(DateTime start, BucketSize size)
    {
        var day = Day(DateOnly.FromDateTime(start));
        var slot = size switch
        {
            BucketSize.Hour => $"{day} {Hour(start)}–{Hour(start.AddHours(1))}",
            BucketSize.Week => T($"Woche ab {day}", $"Week from {day}"),
            _ => day,
        };

        return T($"Nur {slot}  ✕", $"Only {slot}  ✕");
    }
}
