using EveIncomeCockpit.App.Colonies;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the planetary factories: recipes per colony, their state at the last update and the daily output.
/// </summary>
public static partial class UiText
{
    public static string PiProduction => T("Produktion pro Tag", "Output per day");
    public static string PiMeasured => T("Gemessen, Ø im Zeitraum", "Measured, average in the period");
    public static string PiEstimated => T("Laut Rezept, Schätzung", "By recipe, estimate");
    public static string PiProductionLegend => T(
        "Gemessen: PI, die ohne Kauf in den Assets auftaucht (abgeholt), minus PI, die ohne Verkauf verschwindet (zu den Planeten gebracht, auch Zukauf). Schätzung: laufende Fabriken laut Rezept und Lagerstand der letzten Aktualisierung. Beides zum heutigen Preis, kein Einkommen",
        "Measured: PI appearing in the assets without a purchase (picked up), minus PI vanishing without a sale (brought to the planets, bought inputs too). Estimate: running factories by recipe and stock at the last update. Both at today's price, not income");

    public static string MeasuredOutputSummary(MeasuredOutput measured)
    {
        ArgumentNullException.ThrowIfNull(measured);

        if (measured.Observed is not { } observed)
        {
            return T("Zu wenig Messungen im Zeitraum (mindestens ein Tag mit Syncs).", "Too few measurements in the period (at least one day of syncs).");
        }

        static string Value(decimal? value) => value is { } known ? ShortIsk(known) : NotFetched;
        var days = Quantity((long)Math.Round(observed.TotalDays));

        return T($"Eingesetzt {Value(-measured.InputValue)} · netto {Value(measured.NetValue)} pro Tag · gemessen über {days} Tage",
            $"Fed in {Value(-measured.InputValue)} · net {Value(measured.NetValue)} per day · measured over {days} days");
    }
    public static string NoPiProduction => T("Keine laufende Fabrik mit Vorrat.", "No running factory with stock left.");

    public static string UnknownSchematic(int schematicId)
    {
        return T($"Rezept {schematicId}", $"schematic {schematicId}");
    }

    public static string FactoryLines(IReadOnlyList<FactoryRow> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        // One product per line: a run-on line of many factory kinds is hard to scan.
        return string.Join(Environment.NewLine, lines.Select(line => line.Running is { } running && running < line.Count
            ? T($"{line.Count}× {line.Product} ({line.Count - running} stehen)", $"{line.Count}× {line.Product} ({line.Count - running} idle)")
            : $"{line.Count}× {line.Product}"));
    }

    public static string FactoryState(ColonyFactories factories, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(factories);

        return factories.Running switch
        {
            null => T("Fabrikstatus ab dem nächsten Abruf", "Factory state from the next read"),
            0 => T($"alle {factories.Count} Fabriken stehen", $"all {factories.Count} factories idle"),
            { } running => $"{FactoryCounts(running, factories.Count)} · {Supply(factories, now)}",
        };
    }

    public static string FactoryCounts(int running, int count)
    {
        return T($"{running} von {count} Fabriken laufen", $"{running} of {count} factories running");
    }

    private static string Supply(ColonyFactories factories, DateTimeOffset now)
    {
        return factories.SuppliedUntil switch
        {
            null => T("Vorrat wird nicht knapp", "stock does not run low"),
            { } until when until > now => T($"Vorrat bis ca. {DateTime(until)} ({factories.ShortestInput})",
                $"stock until about {DateTime(until)} ({factories.ShortestInput})"),
            { } until => T($"Vorrat vermutlich leer seit {DateTime(until)} ({factories.ShortestInput})",
                $"stock probably empty since {DateTime(until)} ({factories.ShortestInput})"),
        };
    }
}
