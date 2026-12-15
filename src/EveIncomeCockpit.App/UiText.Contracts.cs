using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the contract page.
/// </summary>
public static partial class UiText
{
    public static string SalesPaid => T("Verkäufe per Vertrag", "Contract sales");
    public static string ContractCosts => T("Vertrags- und Kurierkosten", "Contract and courier costs");
    public static string ContractCostsNote => T("Vertragsgebühren und bezahlte Kurierlöhne im Zeitraum; laufende Kosten, keinem Gegenstand zugeordnet.", "Contract fees and courier rewards paid in the period; running costs, not tied to any item.");
    public static string ColumnGoods => T("Ware", "Goods");
    public static string ColumnCollateral => T("Sicherheit (ISK)", "Collateral (ISK)");
    public static string ColumnCosts => T("Kosten (ISK)", "Costs (ISK)");
    public static string OpenJanice => T("Janice-Bewertung öffnen", "Open Janice appraisal");
    public static string PaidWithPendingNote => T("Bezahlt im Zeitraum, an die eigene Corp oder andere (in Klammern mit noch offenen).", "Paid in the period, to the own corp or others (in brackets including still open).");
    public static string CourierRewards => T("Kurier-Einnahmen", "Courier income");
    public static string CourierRewardsNote => T("Abgeschlossene eigene Kurieraufträge mit Walletbeleg.", "Own finished courier jobs with wallet proof.");
    public static string OpenContracts => T("Offene Verkaufsverträge", "Open sale contracts");
    public static string NoContracts => T(
        "Keine Verträge im Zeitraum. Verträge kommen mit dem Modul „Verträge“ eines Charakters.",
        "No contracts in this period. Contracts come with a character's \"Contracts\" module.");
    public static string ColumnPurpose => T("Art", "Kind");
    public static string ColumnStatus => T("Zustand", "Status");
    public static string ColumnContractAmount => T("Preis / Belohnung (ISK)", "Price / reward (ISK)");
    public static string PaymentConflict => T("Zahlung unklar", "payment unclear");
    public static string AssumedMark => T(" (Annahme)", " (assumed)");
    public static string ItemsUnknown => T("Inhalt nicht abgerufen", "Items not fetched");

    public static string ColumnPartner => T("Gegenseite", "Counterparty");
    public static string OwnCorporation => T("eigene Corp", "own corp");
    public static string OwnCharacter => T("eigener Charakter", "own character");
    public static string PublicContract => T("öffentlich", "public");
    public static string OutsideParty => T("extern", "outside");
    public static string AllPurposes => T("Alle Arten", "All kinds");
    public static string AllStatuses => T("Alle Zustände", "All statuses");
    public static string OpenStatuses => T("Offen und in Arbeit", "Open and in progress");
    public static string DoneStatuses => T("Abgeschlossen", "Finished");
    public static string OtherStatuses => T("Abgebrochen und abgelaufen", "Cancelled and expired");
    public static string SearchContract => T("Inhalt oder Titel suchen", "Search content or title");
    public static string ContractDetailTitle => T("Vertrag", "Contract");
    public static string SelectContract => T("Vertrag in der Liste wählen, um Inhalt, Zahlung und Einordnung zu sehen.", "Choose a contract in the list to see its items, payment and classification.");
    public static string DetailIssued => T("Erstellt", "Issued");
    public static string DetailAppraisalShare => T("Appraisal-Satz", "Appraisal rate");
    public static string DetailExpires => T("Läuft ab", "Expires");
    public static string DetailCompleted => T("Abgeschlossen", "Completed");
    public static string DetailPrice => T("Preis", "Price");
    public static string DetailReward => T("Belohnung", "Reward");
    public static string DetailCollateral => T("Sicherheit", "Collateral");
    public static string DetailItems => T("Inhalt", "Items");
    public static string DetailRequested => T("verlangt", "requested");
    public static string DetailPayment => T("Zahlung", "Payment");
    public static string DetailNoPayment => T("Keine Zahlung nachgewiesen.", "No payment proven.");
    public static string DetailIncome => T("Einordnung", "Classification");
    public static string DetailIncomeAssumed => T("Nach Gegenstandsart angenommen, nicht nachgewiesen.", "Assumed from the item types, not proven.");
    public static string DetailByQuantity => T("Gemischter Inhalt ohne Preise: nach Menge aufgeteilt.", "Mixed items without prices: split by quantity.");
    public static string DetailPurpose => T("Art des Vertrags", "Kind of contract");
    public static string AutomaticPurpose => T("Automatisch", "Automatic");
    public static string ManualPurposeMark => T(" (von Hand)", " (set by hand)");

    public static string MoreItems(int count)
    {
        return T($" und {count} weitere", $" and {count} more");
    }

    public static string PaidOn(DateTimeOffset at, string? character)
    {
        return character is null ? DateTime(at) : T($"{DateTime(at)} an {character}", $"{DateTime(at)} to {character}");
    }

    public static string PaidWithPending(decimal paid, decimal pending)
    {
        return pending > 0m ? $"{Isk(paid)} ({Isk(paid + pending)})" : Isk(paid);
    }

    public static string OpenContractsNote(int count)
    {
        return T($"{count} Verträge zum eigenen Preis, noch nicht angenommen.", $"{count} contracts at their own price, not accepted yet.");
    }

    public static string ContractIssues(int conflicts, int unknownItems)
    {
        return T(
            $"{conflicts} Verträge mit mehrdeutiger Zahlung, {unknownItems} mit nicht abgerufenem Inhalt (noch nicht gelesen oder bei CCP nicht mehr verfügbar).",
            $"{conflicts} contracts with ambiguous payment, {unknownItems} with items not fetched (not read yet or no longer available at CCP).");
    }

    public static string PurposeName(ContractPurpose purpose)
    {
        return purpose switch
        {
            ContractPurpose.Buyback => T("Verkauf an Corp", "Sale to corp"),
            ContractPurpose.Sale => T("Verkauf", "Sale"),
            ContractPurpose.Purchase => T("Kauf", "Purchase"),
            ContractPurpose.Courier => T("Kurier", "Courier"),
            ContractPurpose.Internal => T("Intern", "Internal"),
            _ => T("Sonstiger", "Other"),
        };
    }

    public static string ContractCostsDetail(decimal fees, decimal courierPaid, decimal collateralReceived)
    {
        var collateral = collateralReceived > 0m
            ? T($" · Sicherheit erhalten {ShortIsk(collateralReceived)} (kein Gewinn)", $" · collateral received {ShortIsk(collateralReceived)} (no gain)")
            : "";

        return T($"Gebühren {ShortIsk(fees)} · Kurier {ShortIsk(-courierPaid)}{collateral}", $"Fees {ShortIsk(fees)} · courier {ShortIsk(-courierPaid)}{collateral}");
    }

    public static string ContentName(ContractContent content)
    {
        return content switch
        {
            ContractContent.Ore => "Ore",
            ContractContent.Ice => T("Eis", "Ice"),
            ContractContent.PlanetaryGoods => "PI",
            ContractContent.Ships => T("Schiffe", "Ships"),
            ContractContent.Salvage => "Salvage",
            ContractContent.Blueprints => T("Blaupausen", "Blueprints"),
            ContractContent.Hacking => "Hacking",
            ContractContent.Loot => "Loot",
            ContractContent.Other => T("Sonstiges", "Other"),
            _ => T("Gemischt", "Mixed"),
        };
    }

    public static string StatusName(ContractStatus status)
    {
        return status switch
        {
            ContractStatus.Outstanding => T("Offen", "Outstanding"),
            ContractStatus.InProgress => T("In Arbeit", "In progress"),
            ContractStatus.Finished or ContractStatus.FinishedIssuer or ContractStatus.FinishedContractor => T("Abgeschlossen", "Finished"),
            ContractStatus.Cancelled => T("Storniert", "Cancelled"),
            ContractStatus.Rejected => T("Abgelehnt", "Rejected"),
            ContractStatus.Failed => T("Gescheitert", "Failed"),
            ContractStatus.Deleted => T("Gelöscht", "Deleted"),
            ContractStatus.Reversed => T("Rückgängig", "Reversed"),
            _ => T("Sonstiger Status", "Other status"),
        };
    }
}
