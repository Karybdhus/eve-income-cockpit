using System.Globalization;

using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the wealth page and the asset list.
/// </summary>
public static partial class UiText
{
    public static bool IsGerman => Language == UiLanguage.German;

    public static string SecuredWealth => T("Gesichertes Vermögen", "Secured wealth");
    public static string SecuredWealthNote => T("Wallet, Assets und Escrow der Kauforders.", "Wallet, assets and buy-order escrow.");
    public static string PendingWealth => T("Verkaufsorders", "Sell orders");
    public static string PendingWealthNote => T(
        "Verkaufsorders zum eigenen Preis, vor Steuer. Wird erst beim Verkauf echtes Vermögen. Ohne offene Verträge.",
        "Sell orders at their own price, before tax. Becomes real wealth only when sold. Without open contracts.");

    public static string PendingWealthWithContracts(decimal contracts)
    {
        return T(
            $"Verkaufsorders und offene Verkaufsverträge (davon {Isk(contracts)}) zum eigenen Preis, vor Steuer. Wird erst beim Verkauf echtes Vermögen.",
            $"Sell orders and open sale contracts ({Isk(contracts)} of it) at their own price, before tax. Becomes real wealth only when sold.");
    }

    public static string OverallWealth => T("Vermögen insgesamt", "Overall wealth");
    public static string OverallWealthNote => T(
        "So viel hättest du, wenn du alle Verkaufsorders und offenen Verkaufsverträge abbrichst: gesichertes Vermögen plus eingestellte Ware zum Marktwert. Nicht die Summe der beiden Kacheln, denn Verkaufsorders zählen dort zu deinem eigenen Verkaufspreis.",
        "What you would have if you cancelled all sell orders and open sale contracts: secured wealth plus the listed goods at market value. Not the sum of the two tiles, because sell orders count there at your own selling price.");
    public static string MarketValueUnknown => T(
        "Der Marktwert der eingestellten Ware wird nur für den heutigen Stand berechnet und braucht den Inhalt aller offenen Verträge.",
        "The market value of listed goods is only worked out for today's stand and needs the items of every open contract.");
    public static string WealthChangeUnknown => T(
        "Veränderung nicht bekannt: Am Anfang oder Ende des Zeitraums fehlt eine vollständige Messung.",
        "Change unknown: a complete measurement is missing at the start or end of the period.");
    public static string OverallWealthDetail => T("Eingestellte Ware zum Marktwert", "Listed goods at market value");

    public static string MarketValueDetail(decimal? value)
    {
        return value is { } known ? T($"Marktwert {ShortIsk(known)}", $"market value {ShortIsk(known)}") : "";
    }

    public static string UnpricedItems => T("Ohne Preis", "Without price");
    public static string UnpricedItemsNote => T(
        "Stapel ohne Jita- oder CCP-Preis. Nicht geschätzt; BPOs stehen mit NPC-Wert in der Industry-Bibliothek.",
        "Stacks without a Jita or CCP price. Not estimated; BPOs show their NPC value in the industry library.");

    public static string UnpricedBlueprints(int blueprints)
    {
        return blueprints > 0 ? T($"dazu {Quantity(blueprints)} Blueprints ohne Marktpreis", $"plus {Quantity(blueprints)} blueprints without a market price") : "";
    }
    public static string WealthComposition => T("Zusammensetzung", "Composition");
    public static string WealthHistory => T("Verlauf", "History");
    public static string WealthHistoryHint => T(
        "Gesichertes Vermögen plus Verkaufsorders zu deinem Orderpreis, ohne offene Verträge. Für vergangene Tage ist kein Marktwert gespeichert, deshalb liegt der Verlauf über „Vermögen insgesamt“, wenn deine Preise über dem Markt liegen. Die Achse beginnt nicht bei 0.",
        "Secured wealth plus sell orders at your asking price, without open contracts. No market value is stored for past days, so the history is above \"Overall wealth\" when your prices are above the market. The axis does not start at 0.");
    public static string ChangeTotal => T("Insgesamt", "Total");
    public static string WealthChangeHint => T(
        "Wodurch sich das Vermögen zwischen Anfang und Ende des Verlaufs verändert hat, Verkaufsorders zu deinem Orderpreis. Das ist Bewertung, keine Einnahme: Eingestellte Ware wandert zum Beispiel von Module zu Verkaufsorders.",
        "What changed the wealth between the start and end of the history, sell orders at your asking price. This is valuation, not income: listed goods move from modules to sell orders, for example.");
    public static string NoWealthData => T(
        "Noch keine Vermögensdaten. Unter „Charaktere“ das Modul „Vermögen“ wählen, Freigaben erteilen und synchronisieren.",
        "No wealth data yet. Under \"Characters\", select the \"Assets\" module, grant permissions and sync.");
    public static string AssetList => T("Asset-Liste", "Asset list");
    public static string ShowAllItems => T("Alle Items anzeigen", "Show all items");
    public static string IncludedCharacters => T("Charaktere:", "Characters:");
    public static string AllPlaces => T("Alle Orte", "All places");
    public static string UnknownPlace => T("Ort nicht abgerufen", "Place not fetched");
    public static string ColumnItem => T("Gegenstand", "Item");
    public static string ColumnQuantity => T("Menge", "Quantity");
    public static string ColumnPlace => T("Ort", "Place");
    public static string ColumnContainer => T("Steckt in", "Inside");
    public static string ColumnValue => T("Wert (ISK)", "Value (ISK)");
    public static string NoPrice => T("kein Preis", "no price");
    public static string BlueprintCopy => T("Kopie, kein Preis", "copy, no price");
    public static string BlueprintOriginalInLibrary => T("Original, Wert in der Bibliothek", "original, value in the library");
    public static string FallbackPriceMark => T(" (CCP-Ø)", " (CCP avg)");
    public static string PrimeThreshold => T("Wertvolle Items ab (Mio ISK)", "Valuable items from (million ISK)");
    public static string AssetSettings => T("Vermögen", "Assets");

    public static string WealthMissing(int characters)
    {
        return T($"Unvollständig: {characters} Charakter(e) ohne alle Teile. Bekannter Teil:",
            $"Incomplete: {characters} character(s) without all parts. Known part:");
    }

    public static string AssetCount(int shown, int total)
    {
        return T($"{shown} von {total} Stapeln", $"{shown} of {total} stacks");
    }

    public static string UnknownType(int typeId)
    {
        return T("Typ ", "Type ") + typeId.ToString(CultureInfo.InvariantCulture);
    }

    public static string UnnamedPlace(PlaceKind kind, long locationId)
    {
        var id = locationId.ToString(CultureInfo.InvariantCulture);

        return kind == PlaceKind.Structure ? T("Struktur ", "Structure ") + id : T("Ort ", "Place ") + id;
    }

    public static string Quantity(long quantity)
    {
        return quantity.ToString("N0", UiLanguages.Culture(Language));
    }

    public static string WealthCategoryName(WealthCategory category)
    {
        return category switch
        {
            WealthCategory.Wallet => "Wallet",
            WealthCategory.BuyOrderEscrow => T("Escrow Kauforders", "Buy-order escrow"),
            WealthCategory.Ships => T("Schiffe", "Ships"),
            WealthCategory.Modules => T("Module", "Modules"),
            WealthCategory.RawMaterials => T("Rohstoffe", "Raw materials"),
            _ => T("Sonstiges", "Other"),
        };
    }

    /// <summary>A readable name for an ESI location flag; unknown flags are shown as they are.</summary>
    public static string SlotName(string flag)
    {
        ArgumentNullException.ThrowIfNull(flag);

        return flag switch
        {
            _ when flag.StartsWith("HiSlot", StringComparison.Ordinal) => T("High-Slot", "High slot"),
            _ when flag.StartsWith("MedSlot", StringComparison.Ordinal) => T("Mid-Slot", "Mid slot"),
            _ when flag.StartsWith("LoSlot", StringComparison.Ordinal) => T("Low-Slot", "Low slot"),
            _ when flag.StartsWith("RigSlot", StringComparison.Ordinal) => "Rig",
            _ when flag.StartsWith("SubSystemSlot", StringComparison.Ordinal) => T("Subsystem", "Subsystem"),
            "Cargo" => T("Fracht", "Cargo"),
            "DroneBay" => T("Drohnenhangar", "Drone bay"),
            "FighterBay" => T("Fighterhangar", "Fighter bay"),
            "ShipHangar" => T("Schiffshangar", "Ship hangar"),
            "FleetHangar" => T("Flottenhangar", "Fleet hangar"),
            "Unlocked" or "Locked" => T("Container", "Container"),
            _ => flag,
        };
    }

    public static string WealthHistoryRange(DateTimeOffset from, DateTimeOffset until, bool fromFirstMeasurement)
    {
        var range = T($"{DateTime(from)} bis {DateTime(until)}", $"{DateTime(from)} to {DateTime(until)}");

        return fromFirstMeasurement ? range + T(", teils seit erster Messung", ", partly since first measurement") : range;
    }
}
