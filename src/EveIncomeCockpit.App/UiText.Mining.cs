namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the mining page.
/// </summary>
public static partial class UiText
{
    public static string MiningPage => "Mining";
    public static string MinedValue => T("Abgebauter Wert", "Mined value");
    public static string MinedValueNote => T(
        "Schätzwert des abgebauten Erzes zum heutigen Jita-Preis der komprimierten Form, darunter der Wert unkomprimiert. Vermögen, kein Einkommen: Mining verdient erst beim Verkauf.",
        "Estimated value of the ore mined at today's Jita price of its compressed form, the uncompressed value below. Wealth, not income: mining earns only on sale.");
    public static string MiningIncome => T("Mining-Einnahmen", "Mining income");
    public static string MiningIncomeNote => T(
        "Verkauftes Erz, Eis, Gas und Mondmaterial des Zeitraums nach Steuern und Gebühren, egal welcher Charakter verkauft.",
        "Ore, ice, gas and moon material sold in the period after taxes and fees, whichever character sold it.");
    public static string MinedUnits => T("Abgebaute Einheiten", "Units mined");
    public static string MinedUnitsNote => T("Laut Mining-Ledger von CCP, alle Charaktere zusammen.", "According to CCP's mining ledger, all characters together.");
    public static string MiningDays => T("Mining-Tage", "Mining days");
    public static string MiningDaysNote => T("Tage mit mindestens einem Eintrag im Mining-Ledger.", "Days with at least one mining ledger entry.");
    public static string MiningCourse(Core.Income.BucketSize size)
    {
        return size == Core.Income.BucketSize.Week
            ? T("Abgebauter Wert nach Wochen", "Mined value by week")
            : T("Abgebauter Wert nach Tagen", "Mined value by day");
    }
    public static string MiningCourseLegend => T("Schätzwert zum heutigen Preis, kein Einkommen", "Estimate at today's price, not income");
    public static string MinedByType => T("Nach Erzsorte", "By ore type");
    public static string MinedByCharacter => T("Nach Charakter", "By character");
    public static string MinedBySystem => T("Nach System", "By system");
    public static string NoMiningLedger => T(
        "Noch kein Mining-Ledger gelesen. Aktiviere das Modul \"Mining\" auf der Charakterseite und gib die Berechtigung frei; CCP liefert die letzten 30 Tage.",
        "No mining ledger read yet. Enable the \"Mining\" module on the characters page and grant the permission; CCP provides the last 30 days.");
    public static string NoMiningInPeriod => T("Dein Mining-Ledger ist für diesen Zeitraum leer.", "Your mining ledger is empty for this period.");

    public static string MiningCharactersDetail(int characters)
    {
        return T($"{characters} Charaktere", $"{characters} characters");
    }

    public static string MinedValueDetail(decimal rawValue, long unitsWithoutPrice)
    {
        var raw = T($"unkomprimiert {ShortIsk(rawValue)}", $"uncompressed {ShortIsk(rawValue)}");

        return unitsWithoutPrice > 0 ? $"{raw} · {UnpricedUnits(unitsWithoutPrice)}" : raw;
    }

    public static string UnpricedUnits(long units)
    {
        return units > 0 ? T($"{Quantity(units)} Einheiten ohne Preis", $"{Quantity(units)} units without a price") : "";
    }
}
