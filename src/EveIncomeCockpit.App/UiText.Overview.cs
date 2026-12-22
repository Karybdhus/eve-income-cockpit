namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the overview's comparison and hints.
/// </summary>
public static partial class UiText
{
    public static string AreaComparison => T("Bereiche im Vergleich", "Areas compared");
    public static string AreaComparisonLegend => T("Vorzeitraum: gleich lang, direkt davor. Ein Rückgang ist farbig markiert.", "Previous period: same length, right before. A drop is highlighted.");
    public static string ColumnArea => T("Bereich", "Area");
    public static string ColumnPeriod => T("Zeitraum", "Period");
    public static string ColumnPreviousPeriod => T("Vorzeitraum", "Previous");
    public static string ColumnChange => T("Veränderung", "Change");
    public static string Hints => T("Hinweise", "Notes");
    public static string NoHints => T("Nichts zu tun: Sync aktuell, keine offenen Punkte.", "Nothing to do: sync is current, nothing open.");
    public static string NoComparison => T("Kein Vorzeitraum", "No previous period");

    public static string PreviousPeriod(decimal? previous)
    {
        return previous is { } amount ? T($"Vorzeitraum {ShortIsk(amount)}", $"previous period {ShortIsk(amount)}") : "";
    }

    public static string WealthChangeDetail(decimal? change, bool fromFirstMeasurement)
    {
        if (change is not { } amount)
        {
            return "";
        }

        var signed = amount > 0m ? "+" + ShortIsk(amount) : ShortIsk(amount);

        return fromFirstMeasurement
            ? T($"{signed} im Zeitraum, teils seit erster Messung", $"{signed} in the period, partly since first measurement")
            : T($"{signed} im Zeitraum", $"{signed} in the period");
    }

    public static string SignedShortIsk(decimal? amount)
    {
        return amount switch
        {
            null => NotFetched,
            > 0m => "+" + ShortIsk(amount.Value),
            _ => ShortIsk(amount.Value),
        };
    }

    public static string HintStaleSync(DateTimeOffset? lastSync)
    {
        return lastSync is { } at
            ? T($"Letzter vollständiger Sync am {DateTime(at)}: Zahlen können veraltet sein.", $"Last complete sync on {DateTime(at)}: figures may be out of date.")
            : T("Noch kein vollständiger Sync: Zahlen sind unvollständig.", "No complete sync yet: figures are incomplete.");
    }

    public static string HintExpiredColonies(int colonies)
    {
        return T($"{colonies} Kolonien fördern nicht mehr (Extraktor abgelaufen).", $"{colonies} colonies no longer extract (extractor expired).");
    }

    public static string HintExtractorEndsSoon(TimeSpan remaining)
    {
        return T($"Nächster Extraktor endet in {Duration(remaining)}.", $"Next extractor ends in {Duration(remaining)}.");
    }

    public static string HintUnknownProfit(int sales, decimal revenue)
    {
        return T(
            $"{sales} Marktverkäufe ({ShortIsk(revenue)} Umsatz) ohne bekannten Einstand oder zuordenbare Steuer: ihr Gewinn fehlt in den Einnahmen.",
            $"{sales} market sales ({ShortIsk(revenue)} revenue) without a known cost basis or linkable tax: their profit is missing from the income.");
    }

    public static string HintUnassigned(decimal amount, int payments)
    {
        return T($"{ShortIsk(amount)} nicht zugeordnet, {payments} Zahlungen warten auf Prüfung (unten).", $"{ShortIsk(amount)} unassigned, {payments} payments wait for review (below).");
    }


    public static string PartialWealthDetail(decimal knownSecured, int incompleteCharacters)
    {
        return knownSecured == 0m
            ? ""
            : T($"gemessen {ShortIsk(knownSecured)}, {CharacterCount(incompleteCharacters)} unvollständig", $"measured {ShortIsk(knownSecured)}, {CharacterCount(incompleteCharacters)} incomplete");
    }

    private static string CharacterCount(int characters)
    {
        return characters == 1 ? T("1 Charakter", "1 character") : T($"{characters} Charaktere", $"{characters} characters");
    }
}
