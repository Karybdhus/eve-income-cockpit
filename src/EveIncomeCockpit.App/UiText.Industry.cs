using System.Globalization;

using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the industry page.
/// </summary>
public static partial class UiText
{
    public static string IndustryResultTab => T("Ergebnis", "Result");
    public static string IndustryJobsTab => T("Aufträge", "Jobs");
    public static string IndustryLibraryTab => T("Bibliothek", "Library");
    public static string IndustryStructuresTab => T("Strukturen", "Structures");

    public static string IndustryProfit => T("Fertigungsgewinn", "Manufacturing profit");
    public static string IndustryProfitNote => T(
        "Verkaufte Produktion nach Steuern, Gebühren, Material- und Jobkosten, abzüglich Forschung, Kopieren, Invention und abgebrochener Jobs (ihr Material ist verloren). Unverkaufte Produktion ist kein Gewinn.",
        "Sold output after taxes, fees, material and job costs, minus research, copying, invention and cancelled jobs (their materials are lost). Unsold output is no profit.");
    public static string IndustryRevenue => T("Umsatz aus Produktion", "Revenue from output");
    public static string IndustryRevenueNote => T("Marktverkäufe von Einheiten aus eigenen Jobs.", "Market sales of units from own jobs.");
    public static string IndustryJobFees => T("Jobgebühren", "Job fees");
    public static string IndustryJobFeesNote => T(
        "Im Zeitraum bezahlte Gebühren für Fertigung und Reaktionen. Sie stecken in den Kosten der Produkte und zählen beim Verkauf.",
        "Manufacturing and reaction fees paid in the period. They are part of the output's cost and count when it sells.");
    public static string UnsoldOutput => T("Unverkaufte Produktion", "Unsold output");
    public static string UnsoldOutputNote => T("Jita-Wert der Produkte, die du noch besitzt: Vermögen, kein Gewinn.", "Jita value of output you still own: wealth, not profit.");
    public static string IndustryProducts => T("Verkäufe pro Produkt", "Sales per product");
    public static string UnknownProductCost => T(
        "Bei „unbekannt“ fehlt für mindestens einen verkauften Auftrag ein Teil der Kosten. Im Reiter Aufträge steht, was fehlt.",
        "Where it says \"unknown\", part of the cost of at least one sold job is missing. The jobs tab shows what is missing.");
    public static string NoIndustryProducts => T("Keine verkaufte Produktion im Zeitraum.", "No output sold in this period.");
    public static string NoIndustryJobs => T(
        "Noch keine Jobs. Schalte Industrie auf der Charakterseite ein, dann werden die Jobs beim nächsten Abruf gespeichert.",
        "No jobs yet. Enable industry on the characters page; jobs are stored from the next sync on.");
    public static string NoBlueprints => T("Noch keine Blueprints abgerufen.", "No blueprints read yet.");
    public static string ColumnStart => T("Beginn", "Start");
    public static string ColumnEnd => T("Ende", "End");
    public static string ColumnActivity => T("Tätigkeit", "Activity");
    public static string ColumnProduct => T("Produkt", "Product");
    public static string ColumnRuns => "Runs";
    public static string ColumnFacility => T("Anlage", "Facility");
    public static string ColumnJobFee => T("Gebühr", "Fee");
    public static string ColumnUnitCost => T("Kosten je Stück", "Cost per unit");
    public static string ColumnBlueprint => "Blueprint";
    public static string ColumnMe => "ME";
    public static string ColumnTe => "TE";
    public static string ColumnBlueprintKind => T("Art", "Kind");
    public static string ColumnUnits => T("Stück", "Units");
    public static string NotDeliveredYet => T("noch nicht geliefert", "not delivered yet");
    public static string Unlimited => T("unbegrenzt", "unlimited");
    public static string BlueprintOriginalShort => "BPO";
    public static string BlueprintCopyShort => "BPC";

    public static string StructureProfiles => T("Strukturprofile", "Structure profiles");
    public static string StructureProfilesNote => T(
        "Ein Profil legt den Materialfaktor einer Anlage fest, zum Beispiel 0,94842 für eine Sotiyo mit Rigs. Ohne Profil bleiben die Kosten an Spielerstrukturen unbekannt. Änderungen gelten ab ihrem Datum, abgeschlossene Jobs behalten ihren Faktor.",
        "A profile sets a facility's material factor, for example 0.94842 for a rigged Sotiyo. Without a profile, costs at player structures stay unknown. Changes apply from their date; finished jobs keep their factor.");
    public static string NoStructureProfiles => T("Noch keine Profile.", "No profiles yet.");
    public static string ProfileName => "Name";
    public static string ProfileFacility => T("Anlage aus deinen Jobs", "Facility from your jobs");
    public static string ProfileFactor => T("Materialfaktor", "Material factor");
    public static string ProfileProducts => T("Nur für Produkte (Namen, kommagetrennt; leer = alle)", "Only for products (names, comma separated; empty = all)");
    public static string ProfileValidFrom => T("Gültig ab", "Valid from");
    public static string ProfileAutomatic => T("Automatisch auf Jobs dieser Anlage anwenden", "Apply to jobs at this facility automatically");
    public static string ProfileSystem => "System";
    public static string ProfileStructureType => T("Strukturtyp", "Structure type");
    public static string ProfileRigs => "Rigs";
    public static string ProfileNote => T("Notiz", "Note");
    public static string NewProfile => T("Neues Profil", "New profile");
    public static string SaveProfile => T("Speichern", "Save");
    public static string EditProfile => T("Bearbeiten", "Edit");
    public static string ArchiveProfile => T("Archivieren", "Archive");
    public static string ProfileFactorInvalid => T("Der Faktor muss größer als 0 und höchstens 1 sein, mit bis zu 8 Nachkommastellen.", "The factor must be above 0 and at most 1, with up to 8 decimals.");
    public static string ProfileNameMissing => T("Bitte einen Namen eingeben.", "Please enter a name.");

    public static string Factor(decimal factor)
    {
        return factor.ToString("0.########", UiLanguages.Culture(Language));
    }

    /// <summary>Accepts a comma or a point as decimal separator, as users type both.</summary>
    public static decimal? ParseFactor(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var factor)
            ? factor
            : null;
    }

    public static string UnknownProducts(IEnumerable<string> names)
    {
        var list = string.Join(", ", names);

        return T($"Unbekannte Produkte: {list}", $"Unknown products: {list}");
    }

    public static string SalesWithUnknownCost(int count)
    {
        return count == 0 ? "" : T($"{count} Verkäufe mit unbekannten Kosten nicht enthalten", $"{count} sales with unknown cost not included");
    }

    public static string CancelledWithUnknownCost(int count)
    {
        return count == 0 ? "" : T($"{count} abgebrochene Jobs mit unbekanntem Materialverlust nicht enthalten", $"{count} cancelled jobs with unknown material loss not included");
    }

    public static string UnsoldOutputCost(decimal? cost)
    {
        return cost is { } known ? T($"Kosten {ShortIsk(known)}", $"cost {ShortIsk(known)}") : "";
    }

    public static string IndustryProfitDetail(IndustryBalance balance)
    {
        ArgumentNullException.ThrowIfNull(balance);

        return T(
            $"Markt {ShortIsk(balance.MarketProfit)} · Verträge {ShortIsk(balance.ContractProfit)} · laufende Kosten {ShortIsk(balance.RunningFees)} · abgebrochen {ShortIsk(balance.CancelledMaterials)}",
            $"market {ShortIsk(balance.MarketProfit)} · contracts {ShortIsk(balance.ContractProfit)} · running costs {ShortIsk(balance.RunningFees)} · cancelled {ShortIsk(balance.CancelledMaterials)}");
    }

    public static string ActivityName(IndustryActivity activity)
    {
        return activity switch
        {
            IndustryActivity.Manufacturing => T("Fertigung", "Manufacturing"),
            IndustryActivity.Reaction => T("Reaktion", "Reaction"),
            IndustryActivity.Invention => "Invention",
            IndustryActivity.Copying => T("Kopieren", "Copying"),
            IndustryActivity.MaterialEfficiencyResearch => T("ME-Forschung", "ME research"),
            IndustryActivity.TimeEfficiencyResearch => T("TE-Forschung", "TE research"),
            _ => T("Sonstiges", "Other"),
        };
    }

    public static string JobStatusName(IndustryJobStatus status)
    {
        return status switch
        {
            IndustryJobStatus.Active => T("läuft", "active"),
            IndustryJobStatus.Paused => T("pausiert", "paused"),
            IndustryJobStatus.Ready => T("fertig", "ready"),
            IndustryJobStatus.Delivered => T("geliefert", "delivered"),
            IndustryJobStatus.Cancelled => T("abgebrochen", "cancelled"),
            _ => T("zurückgesetzt", "reverted"),
        };
    }

    /// <summary>Says what is missing, so the user can fix it (for example by adding a structure profile).</summary>
    public static string JobCostStateName(JobCostState state)
    {
        return state switch
        {
            JobCostState.NotProduction => "",
            JobCostState.NoRecipe => T("Rezept unbekannt", "recipe unknown"),
            JobCostState.UnknownEfficiency => T("ME unbekannt", "ME unknown"),
            JobCostState.NoStructureProfile => T("Strukturprofil fehlt", "structure profile missing"),
            JobCostState.BlueprintPriceOpen => T("Preis der gekauften BPC offen", "price of bought BPC open"),
            JobCostState.UnknownFees => T("Gebühr unbekannt", "fee unknown"),
            _ => "",
        };
    }
}
