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
    public static string PendingWealth => T("Ausstehend (vor Steuer)", "Pending (before tax)");
    public static string PendingWealthNote => T(
        "Verkaufsorders zum eigenen Preis. Wird erst beim Verkauf echtes Vermögen. Ohne offene Verträge.",
        "Sell orders at their own price. Becomes real wealth only when sold. Without open contracts.");

    public static string PendingWealthWithContracts(decimal contracts)
    {
        return T(
            $"Verkaufsorders und offene Verkaufsverträge (davon {Isk(contracts)}) zum eigenen Preis. Wird erst beim Verkauf echtes Vermögen.",
            $"Sell orders and open sale contracts ({Isk(contracts)} of it) at their own price. Becomes real wealth only when sold.");
    }

    public static string UnpricedItems => T("Ohne Preis", "Without price");
    public static string UnpricedItemsNote => T(
        "Stapel ohne Jita- oder CCP-Preis und Blueprint-Kopien. Nicht geschätzt.",
        "Stacks without a Jita or CCP price and blueprint copies. Not estimated.");
    public static string WealthComposition => T("Zusammensetzung", "Composition");
    public static string WealthHistory => T("Verlauf", "History");
    public static string WealthHistoryHint => T(
        "Gestrichelt: keine Messung dazwischen. Vermögen ist Bewertung, keine Einnahme.",
        "Dashed: no measurement in between. Wealth is valuation, not income.");
    public static string NoWealthData => T(
        "Noch keine Vermögensdaten. Unter „Charaktere“ das Modul „Vermögen“ wählen, Freigaben erteilen und synchronisieren.",
        "No wealth data yet. Under \"Characters\", select the \"Assets\" module, grant permissions and sync.");
    public static string AssetList => T("Asset-Liste", "Asset list");
    public static string ShowAllItems => T("Alle Items anzeigen", "Show all items");
    public static string IncludedCharacters => T("Charaktere:", "Characters:");
    public static string AllPlaces => T("Alle Orte", "All places");
    public static string UnknownPlace => T("Ort unbekannt", "Unknown place");
    public static string ColumnItem => T("Gegenstand", "Item");
    public static string ColumnQuantity => T("Menge", "Quantity");
    public static string ColumnPlace => T("Ort", "Place");
    public static string ColumnContainer => T("Steckt in", "Inside");
    public static string ColumnValue => T("Wert", "Value");
    public static string NoPrice => T("kein Preis", "no price");
    public static string BlueprintCopy => T("Kopie, kein Preis", "copy, no price");
    public static string PrimeThreshold => T("Wertvolle Items ab (Mio ISK)", "Valuable items from (million ISK)");
    public static string AssetSettings => T("Vermögen", "Assets");

    public static string WealthMissing(int characters)
    {
        return T($"Unvollständig: {characters} Charakter(e) ohne alle Teile. Bekannter Teil:",
            $"Incomplete: {characters} character(s) without all parts. Known part:");
    }

    // A blueprint original on the CCP average says why: no public contract offers it at its ME/TE.
    public static string PriceMark(PriceSource? source, bool isBlueprintOriginal)
    {
        return source switch
        {
            PriceSource.ContractOffer => T(" (Vertrag)", " (contract)"),
            PriceSource.CcpAverage when isBlueprintOriginal => T(" (CCP-Ø, ohne Vertragsvergleich)", " (CCP avg, no contract match)"),
            PriceSource.CcpAverage => T(" (CCP-Ø)", " (CCP avg)"),
            _ => "",
        };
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

    public static string WealthChangeSince(decimal change, DateTimeOffset since)
    {
        return T($"{SignedIsk(change)} seit {DateTime(since)}", $"{SignedIsk(change)} since {DateTime(since)}");
    }

    public static string WealthChangeSinceFirst(decimal change)
    {
        return T($"{SignedIsk(change)} im Zeitraum, teils seit erster Messung", $"{SignedIsk(change)} in the period, partly since first measurement");
    }

    private static string SignedIsk(decimal amount)
    {
        return amount > 0m ? "+" + Isk(amount) : Isk(amount);
    }
}
