using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the fee calculator card on the trading page.
/// </summary>
public static partial class UiText
{
    public static string FeeCalculatorTitle => T("Gebührenrechner (Schätzung)", "Fee calculator (estimate)");
    public static string FeeCharacter => T("Charakter", "Character");
    public static string FeePlace => T("Ort", "Place");
    public static string FeeOperationLabel => T("Vorgang", "Action");
    public static string PlayerStructure => T("Spieler-Struktur", "Player structure");
    public static string StructureOwnerPercent => T("Brokersatz des Besitzers (%)", "Owner's broker rate (%)");
    public static string FeeQuantity => T("Stückzahl", "Quantity");
    public static string FeeUnitPrice => T("Stückpreis (ISK)", "Unit price (ISK)");
    public static string FeePreviousUnitPrice => T("Bisheriger Stückpreis (ISK)", "Previous unit price (ISK)");
    public static string FeeBrokerResult => T("Brokergebühr", "Broker fee");
    public static string FeeTaxResult => T("Verkaufssteuer", "Sales tax");
    public static string FeeNetResult => T("Netto", "Net");

    public static string FeeBasisMissing => T(
        "Für keinen Charakter ist die Gebührenbasis bekannt. Bitte das Modul „Skills und Standings“ bei einem Charakter freischalten und synchronisieren.",
        "No character has a known fee basis yet. Please enable the \"Skills and standings\" module for a character and sync.");

    public static string StationOwnerMissing => T(
        "Der Betreiber dieser Station ist noch nicht bekannt; er wird beim nächsten Sync gelesen.",
        "The owner of this station is not known yet; it is read with the next sync.");

    public static string StructureRateMissing => T(
        "Bitte den Brokersatz des Strukturbesitzers eingeben; der SCC-Aufschlag von 0,5 % kommt dazu.",
        "Please enter the structure owner's broker rate; the SCC surcharge of 0.5 % is added.");

    public static string TradeHubName(long stationId)
    {
        return stationId switch
        {
            60003760 => "Jita 4-4",
            60008494 => "Amarr VIII",
            60011866 => "Dodixie IX-20",
            60005686 => "Hek VIII-12",
            60004588 => "Rens VI-8",
            _ => $"Station {stationId}",
        };
    }

    public static string FeeOperationName(FeeOperation operation)
    {
        return operation switch
        {
            FeeOperation.SellOrder => T("Verkaufsorder", "Sell order"),
            FeeOperation.InstantSell => T("Sofortverkauf an Kauforder", "Instant sell into buy order"),
            FeeOperation.BuyOrder => T("Kauforder", "Buy order"),
            FeeOperation.PriceChange => T("Preisänderung", "Price change"),
            _ => operation.ToString(),
        };
    }

    // Broker rates differ in the third decimal place, so one decimal would hide what standings change.
    private static string RatePercent(decimal rate)
    {
        return rate.ToString("P3", Localization.UiLanguages.Culture(Language));
    }

    public static string FeeRatesText(FeeRates rates)
    {
        ArgumentNullException.ThrowIfNull(rates);

        return T(
            $"Sätze: Broker {RatePercent(rates.BrokerRate)} · Steuer {RatePercent(rates.SalesTaxRate)} · Rabatt bei Preisänderung {Percent(rates.RelistDiscount)}",
            $"Rates: broker {RatePercent(rates.BrokerRate)} · tax {RatePercent(rates.SalesTaxRate)} · price change discount {Percent(rates.RelistDiscount)}");
    }
}
