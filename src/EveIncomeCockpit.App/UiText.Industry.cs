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
        "Bei „nicht abgerufen“ fehlt für mindestens einen verkauften Auftrag ein Teil der Kosten. Im Reiter Aufträge steht, was fehlt.",
        "Where it says \"not fetched\", part of the cost of at least one sold job is missing. The jobs tab shows what is missing.");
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
    public static string ColumnJobFee => T("Gebühr (ISK)", "Fee (ISK)");
    public static string ColumnUnitCost => T("Kosten je Stück (ISK)", "Cost per unit (ISK)");
    public static string ColumnBlueprint => "Blueprint";
    public static string ColumnMe => "ME";
    public static string ColumnTe => "TE";
    public static string ColumnBlueprintKind => T("Art", "Kind");
    public static string ColumnUnits => T("Stück", "Units");
    public static string NotDeliveredYet => T("noch nicht geliefert", "not delivered yet");
    public static string Unlimited => T("unbegrenzt", "unlimited");
    public static string BlueprintOriginalShort => "BPO";
    public static string BlueprintCopyShort => "BPC";
    public static string ColumnNpcValue => T("NPC-Wert (ISK)", "NPC value (ISK)");

    // Blueprint originals count only here, at what an NPC seeds them for; they are not part of the wealth.
    public static string LibraryNpcValue(decimal total)
    {
        return T(
            $"BPOs zum NPC-Einkaufspreis: {Isk(total)}. Nicht im Vermögen enthalten, Forschung (ME/TE) nicht bewertet.",
            $"BPOs at their NPC price: {Isk(total)}. Not part of the wealth, research (ME/TE) not valued.");
    }

    public static string StructureProfiles => T("Strukturprofile", "Structure profiles");
    public static string StructureProfilesNote => T(
        "Ein Profil legt den Materialfaktor einer Anlage fest, zum Beispiel 0,94842 für eine Sotiyo mit Rigs. Ohne Profil rechnet die App mit der Struktur ohne Rigs, also mit den höchsten Materialkosten, und setzt „Default-Struktur“ vor die Anlage des Jobs. Änderungen gelten ab ihrem Datum, abgeschlossene Jobs behalten ihren Faktor.",
        "A profile sets a facility's material factor, for example 0.94842 for a rigged Sotiyo. Without a profile the app assumes the structure has no rigs, the highest material cost, and marks the facility of the job \"default structure\". Changes apply from their date; finished jobs keep their factor.");
    public static string NoStructureProfiles => T("Noch keine Profile.", "No profiles yet.");
    public static string ProfileName => "Name";
    public static string ProfileFacility => T("Anlage aus deinen Jobs", "Facility from your jobs");
    public static string ProfileFactor => T("Materialfaktor", "Material factor");
    public static string ProfileProducts => T("Nur für Produkte (Namen, kommagetrennt; leer = alle)", "Only for products (names, comma separated; empty = all)");
    public static string ProfileValidFrom => T("Gültig ab", "Valid from");
    public static string ProfileAutomatic => T("Automatisch auf Jobs dieser Anlage anwenden", "Apply to jobs at this facility automatically");
    public static string ProfileSystem => "System";
    public static string ProfileStructureType => T("Strukturtyp", "Structure type");
    public static string ProfileRig => T("Material-Rig (wirkt nur auf seine Produktgruppen, dafür die Produktliste eingrenzen)", "Material rig (covers only its product groups; narrow the product list for that)");
    public static string WithDefaultStructure(string facility)
    {
        return T($"Default-Struktur · {facility}", $"Default structure · {facility}");
    }

    public static string NpcStationNeedsNoProfile => T("NPC-Station: kein Bonus, Kosten werden ohne Profil mit Faktor 1 gerechnet.", "NPC station: no bonus, costs use factor 1 without a profile.");
    public static string StructureSetupUnknown => T(
        "Typ oder Sicherheit dieser Struktur sind noch nicht bekannt. Sie kommen mit der Freigabe „Namen von Spielerstrukturen“ für einen Charakter mit Andockrecht. Bis dahin den Faktor von Hand eintragen.",
        "Type or security of this structure are not known yet. They come with the \"Player structure names\" permission for a character with docking access. Until then, enter the factor by hand.");

    public static string RigLabel(RigTier rig)
    {
        return rig switch
        {
            RigTier.Tech1 => T("T1-Rig (2 %)", "T1 rig (2%)"),
            RigTier.Tech2 => T("T2-Rig (2,4 %)", "T2 rig (2.4%)"),
            _ => T("Kein Rig", "No rig"),
        };
    }

    public static string SecurityBandName(SecurityBand band)
    {
        return band switch
        {
            SecurityBand.HighSec => "Highsec",
            SecurityBand.LowSec => "Lowsec",
            _ => T("Nullsec/Wurmloch", "Nullsec/wormhole"),
        };
    }

    // EVE rounds to one decimal, but shows anything above 0.0 and below 0.05 as 0.1.
    public static string SystemWithSecurity(string system, decimal? security)
    {
        if (security is not { } value)
        {
            return system;
        }

        var shown = value is > 0m and < 0.05m ? 0.1m : Math.Round(value, 1, MidpointRounding.AwayFromZero);

        return $"{system} ({shown.ToString("0.0", UiLanguages.Culture(Language))})";
    }

    public static string FactorSuggestion(int structureTypeId, RigTier rig, decimal? security, decimal factor)
    {
        var culture = UiLanguages.Culture(Language);
        string Percent(decimal share) => (share * 100m).ToString("0.##", culture) + " %";
        var role = T("Rollenbonus ", "Role bonus ") + Percent(StructureBonus.RoleBonus(structureTypeId));
        var rigPart = rig == RigTier.None || security is not { } known
            ? T("kein Rig", "no rig")
            : $"Rig {Percent(StructureBonus.RigBonus(rig))} × {StructureBonus.SecurityMultiplier(structureTypeId, StructureBonus.BandOf(known)).ToString("0.0", culture)} ({SecurityBandName(StructureBonus.BandOf(known))})";

        return T($"Vorschlag: {role}, {rigPart} = {Factor(factor)}", $"Suggested: {role}, {rigPart} = {Factor(factor)}");
    }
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

        return T($"Produkte nicht gefunden: {list}", $"Products not found: {list}");
    }

    public static string SalesWithUnknownCost(int count)
    {
        return count == 0 ? "" : T($"{count} Verkäufe ohne vollständig abgerufene Kosten nicht enthalten", $"{count} sales without fully fetched cost not included");
    }

    public static string CancelledWithUnknownCost(int count)
    {
        return count == 0 ? "" : T($"{count} abgebrochene Jobs ohne abgerufenen Materialverlust nicht enthalten", $"{count} cancelled jobs without fetched material loss not included");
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
            JobCostState.NoRecipe => T("Rezept nicht abgerufen", "recipe not fetched"),
            JobCostState.UnknownEfficiency => T("ME nicht abgerufen", "ME not fetched"),
            JobCostState.ConflictingStructureProfiles => T("Strukturprofile widersprechen sich", "structure profiles conflict"),
            JobCostState.BlueprintPriceOpen => T("Preis der gekauften BPC offen", "price of bought BPC open"),
            JobCostState.UnknownFees => T("Gebühr nicht abgerufen", "fee not fetched"),
            _ => "",
        };
    }
}
