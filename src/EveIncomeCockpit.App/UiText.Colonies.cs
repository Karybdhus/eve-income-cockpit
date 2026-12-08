using EveIncomeCockpit.Core.Colonies;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the planetary industry page.
/// </summary>
public static partial class UiText
{
    public static string NoExtractorRunning => T("kein Extraktor läuft", "no extractor running");
    public static string ColonyPage => T("Planetare Industrie", "Planetary industry");
    public static string PiIncome => T("PI-Einnahmen", "PI income");
    public static string PiIncomeNote => T(
        "Verkaufte P0- bis P4-Produkte des Zeitraums nach Steuern und Gebühren (Markt und Verträge), abzüglich POCO-Steuer, Koloniebau und Zukauf.",
        "P0 to P4 products sold in the period after taxes and fees (market and contracts), less POCO tax, colony construction and purchases.");
    public static string PiCosts => T("PI-Kosten", "PI costs");
    public static string PiCostsNote => T(
        "Import- und Exportsteuer der Zollstationen, Koloniebau und zugekaufte PI im Zeitraum, soweit sie keine Industrie verbraucht hat; schon in den PI-Einnahmen abgezogen.",
        "Import and export tax of the customs offices, colony construction and bought PI in the period that no industry job used; already deducted from PI income.");
    public static string ColonyCount => T("Kolonien", "Colonies");
    public static string ColonyCountNote => T("Laut letztem Abruf aller Charaktere.", "According to the latest read of all characters.");
    public static string NextExpiry => T("Nächster Extraktor endet", "Next extractor ends");
    public static string NextExpiryNote => T(
        "Frühestes Ende eines laufenden Extraktors. Abgelaufene Extraktoren fördern nichts mehr.",
        "Earliest end of a running extractor. Expired extractors produce nothing.");
    public static string ColonyList => T("Kolonien", "Colonies");
    public static string PiSold => T("Verkäufe nach Produkt", "Sales by product");
    public static string PiSoldLegend => T("Markt nach Steuern und Gebühren, Verträge anteilig nach Wert", "Market after taxes and fees, contracts split by value");
    public static string PiStored => T("PI-Bestand in den Assets", "PI goods in the assets");
    public static string PiStoredLegend => T("Letzter Asset-Abruf aller Charaktere, Schätzwert zum heutigen Preis, kein Einkommen",
        "Latest asset read of all characters, estimate at today's price, not income");
    public static string NoColonies => T(
        "Noch keine Kolonien gelesen. Aktiviere das Modul \"Planetare Industrie\" auf der Charakterseite und gib die Berechtigung frei.",
        "No colonies read yet. Enable the \"Planetary industry\" module on the characters page and grant the permission.");
    public static string NoPiSales => T("Keine PI-Verkäufe im Zeitraum.", "No PI sales in this period.");

    public static string PiCostsDetail(decimal pocoTaxes, decimal construction, decimal purchases, int unpriced)
    {
        var parts = T($"POCO {ShortIsk(pocoTaxes)} · Koloniebau {ShortIsk(construction)} · Zukauf {ShortIsk(purchases)}",
            $"POCO {ShortIsk(pocoTaxes)} · construction {ShortIsk(construction)} · bought {ShortIsk(purchases)}");

        return unpriced == 0 ? parts : T($"{parts} · {unpriced} Zukäufe ohne Preis", $"{parts} · {unpriced} purchases without price");
    }

    public static string ExtractorCounts(int running, int expired)
    {
        return T($"{running} Extraktoren laufen · {expired} abgelaufen", $"{running} extractors running · {expired} expired");
    }

    public static string ColonyStateText(ColonyStatus status, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(status);

        return status.State switch
        {
            ColonyState.Expired => status.Expired == 1
                ? T("Extraktor abgelaufen", "Extractor expired")
                : T($"{status.Expired} Extraktoren abgelaufen", $"{status.Expired} extractors expired"),
            ColonyState.Extracting => T($"läuft noch {Duration(status.NextExpiry!.Value - now)}", $"runs {Duration(status.NextExpiry!.Value - now)} more"),
            _ => T("ohne Extraktor", "no extractor"),
        };
    }

    public static string ColonyDetail(string planetType, int upgradeLevel)
    {
        return T($"{PlanetTypeName(planetType)} · Stufe {upgradeLevel}", $"{PlanetTypeName(planetType)} · level {upgradeLevel}");
    }

    public static string ColonySectionSummary(int colonies, int running, int expired, TimeSpan? nextEnd)
    {
        var counts = T($"{colonies} Kolonien · {running} Extraktoren laufen · {expired} abgelaufen",
            $"{colonies} colonies · {running} extractors running · {expired} expired");

        return nextEnd is { } left ? T($"{counts} · nächstes Ende in {Duration(left)}", $"{counts} · next end in {Duration(left)}") : counts;
    }

    public static string ColonyUpdated(DateTimeOffset lastUpdate)
    {
        return T($"aktualisiert {DateTime(lastUpdate)}", $"updated {DateTime(lastUpdate)}");
    }

    public static string PlanetTypeName(string planetType)
    {
        return planetType switch
        {
            "barren" => T("Karg", "Barren"),
            "gas" => "Gas",
            "ice" => T("Eis", "Ice"),
            "lava" => "Lava",
            "oceanic" => T("Ozean", "Oceanic"),
            "plasma" => "Plasma",
            "storm" => T("Sturm", "Storm"),
            "temperate" => T("Gemäßigt", "Temperate"),
            _ => planetType,
        };
    }
}
