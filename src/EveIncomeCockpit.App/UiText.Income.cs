using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the overview and income pages.
/// </summary>
public static partial class UiText
{
    public static string Period => T("Zeitraum", "Period");
    public static string Today => T("Heute", "Today");
    public static string AllTime => T("Gesamt", "All time");
    public static string CustomPeriod => T("Eigener Zeitraum …", "Custom range …");
    public static string Month => T("Monat", "Month");
    public static string From => T("Von", "From");
    public static string To => T("Bis", "To");
    public static string IncomeTotal => T("Einnahmen gesamt", "Total income");
    /// <summary>A figure whose data was not read (yet) or cannot be read; never shown as 0.</summary>
    public static string NotFetched => T("nicht abgerufen", "not fetched");

    /// <summary>Why a figure says "not fetched": the module that reads it is off or has not synced yet.</summary>
    public static string NotFetchedReason(DataModule module)
    {
        var name = ModuleName(module);

        return T(
            $"Die Daten dafür wurden noch nicht abgerufen. Unter „Charaktere“ das Modul „{name}“ freigeben und synchronisieren.",
            $"The data for this has not been fetched yet. Under \"Characters\", grant the \"{name}\" module and sync.");
    }

    public static string NotFetchedPriceReason => T(
        "Für mindestens einen Posten liegt noch kein Jita-Preis vor. Der nächste Sync holt ihn.",
        "At least one item has no Jita price yet. The next sync fetches it.");

    public static string NotFetchedOrdersReason => T(
        $"Die Kauforders wurden noch nicht abgerufen. Ein Sync mit dem Modul „{ModuleName(DataModule.Assets)}“ holt sie.",
        $"The buy orders have not been fetched yet. A sync with the \"{ModuleName(DataModule.Assets)}\" module fetches them.");
    public static string Unassigned => T("Nicht zugeordnet", "Unassigned");
    public static string NoWalletData => T(
        "Noch keine Wallet-Daten. Unter „Charaktere“ das Modul „Wallet“ wählen, Freigaben erteilen und synchronisieren.",
        "No wallet data yet. Under \"Characters\", select the \"Wallet\" module, grant permissions and sync.");
    public static string PreviousPage => T("Zurück", "Previous");
    public static string NextPage => T("Weiter", "Next");
    public static string Payments => T("Transaktionen", "Transactions");
    public static string ColumnDate => T("Datum", "Date");
    public static string ColumnCharacter => T("Charakter", "Character");
    public static string ColumnType => T("Art", "Type");
    public static string ColumnAmount => T("Betrag (ISK)", "Amount (ISK)");

    public static string ColumnLegendAmount => T("Betrag", "Amount");
    public static string SyncOnStart => T("Beim Start synchronisieren", "Sync at startup");
    public static string ColumnPaidAt => T("Bezahlt am", "Paid at");
    public static string ColumnSource => T("Beleg", "Evidence");
    public static string AllPayments => T("Alle Transaktionen", "All transactions");
    public static string IncomeTotalNote => T(
        "belegte Einnahmen im Zeitraum, abzüglich Kurierlöhne, ohne Verkauf von Startbestand",
        "proven income in the period, less courier rewards, without opening stock sales");
    public static string LiquidationOutsideTotal => T("Startbestand verkauft *", "Opening stock sold *");
    public static string LiquidationTile => T("Verkauf von Startbestand (nicht in der Summe)", "Opening stock sales (not in the total)");
    public static string TradingTileHint => T(
        "Der Betrag ist der Handelsgewinn: Verkäufe abzüglich Einkaufspreis, Verkaufssteuer und Maklergebühren.\n\n"
        + "Ein Klick listet die Buchungen dahinter: Verkäufe gehandelter Ware, Einkäufe, Maklergebühren und Verkaufssteuer. "
        + "Ihre Summe ist nicht der Gewinn, denn Einkäufe stehen am Tag der Zahlung in der Liste und zählen erst beim Verkauf zum Gewinn. "
        + "Verkäufe von Erz, Loot und anderer eigener Ware stehen unter ihrer eigenen Kachel.",
        "The figure is the trading profit: sales less purchase price, sales tax and broker fees.\n\n"
        + "A click lists the payments behind it: sales of traded goods, purchases, broker fees and sales tax. "
        + "Their sum is not the profit, because purchases are listed on the day they are paid and only count towards the profit once sold. "
        + "Sales of ore, loot and other own goods are listed under their own tile.");
    public static string LiquidationNote => T(
        "* Verkauf von Startbestand macht Vermögen zu ISK und zählt nicht zu den Einnahmen.",
        "* Selling opening stock turns wealth into ISK and does not count as income.");
    public static string CourierCosts => T("Kurierlöhne", "Courier rewards");
    public static string WalletBalance => T("Wallet-Saldo", "Wallet balance");
    public static string WalletBalanceNote => T("letzter Stand aller Charaktere, kein Einkommen", "latest balance of all characters, not income");
    public static string FeesAndTaxes => T("Gebühren und Steuern", "Fees and taxes");
    public static string FeesAndTaxesNote => T(
        "Makler, Verkaufssteuer (beide im Handelsgewinn schon abgezogen), POCO, Industrie",
        "broker, sales tax (both already deducted in the trading profit), POCO, industry");
    public static string UnassignedNote => T("Eingänge ohne Beleg, zählen nicht", "income without evidence, not counted");
    public static string Breakdown => T("Einnahmen nach Kategorie", "Income by category");
    public static string RecentIncome => T("Letzte Einnahmen", "Latest income");
    public static string NoIncomeInPeriod => T("Keine belegten Einnahmen in diesem Zeitraum.", "No proven income in this period.");

    public static string TradedItem(string itemName, long quantity)
    {
        return $"{itemName} × {Quantity(quantity)}";
    }

    /// <summary>The first of several contract lines, standing for all of them.</summary>
    public static string FirstOfSeveral(string first, int more)
    {
        return more <= 0 ? first : T($"{first} und {more} weitere", $"{first} and {more} more");
    }

    public static string PageOf(int page, int pages)
    {
        return T($"Seite {page} von {pages}", $"Page {page} of {pages}");
    }

    public static string PaymentCount(int count)
    {
        return T($"{count} im Zeitraum", $"{count} in the period");
    }

    public static string DataStatus(int characters, DateTimeOffset? lastCompleteSync)
    {
        var synced = lastCompleteSync is { } time
            ? T("letzter vollständiger Sync ", "last full sync ") + Format(time, "g")
            : NeverSynced;

        return T($"{characters} Charaktere verbunden · ", $"{characters} characters connected · ") + synced;
    }

    public static string MonthName(int year, int month)
    {
        return new DateTime(year, month, 1).ToString("MMMM yyyy", UiLanguages.Culture(Language));
    }

    public static string LastDays(int days)
    {
        return T($"{days} Tage", $"{days} days");
    }

    /// <summary>Cents only where they still matter: from 1,000 ISK on they are noise that makes figures harder to read.</summary>
    public static string Isk(decimal amount)
    {
        var number = TableIsk(amount);

        // English puts the currency before the amount, German after it.
        return T(number + " ISK", "ISK " + number);
    }

    /// <summary>
    /// An amount without its unit, for columns whose head names it ("Profit (ISK)"): the unit in every cell takes
    /// width the figures need. Cents as in <see cref="Isk"/>.
    /// </summary>
    public static string TableIsk(decimal amount)
    {
        var format = Math.Abs(amount) >= 1_000m ? "N0" : "N2";

        return amount.ToString(format, UiLanguages.Culture(Language));
    }

    // An amount that was never read says so instead of 0 (domain rule "not fetched").
    public static string IskOrNotFetched(decimal? amount) => amount is { } known ? Isk(known) : NotFetched;

    public static string TableIskOrNotFetched(decimal? amount) => amount is { } known ? TableIsk(known) : NotFetched;

    public static string ShortIskOrNotFetched(decimal? amount) => amount is { } known ? ShortIsk(known) : NotFetched;

    public static string Percent(decimal share)
    {
        return share.ToString("P1", UiLanguages.Culture(Language));
    }

    /// <summary>A share without the percent sign, for columns whose head names it ("Share (%)").</summary>
    public static string TablePercent(decimal share)
    {
        return (share * 100m).ToString("N1", UiLanguages.Culture(Language));
    }

    public static string DateTime(DateTimeOffset time)
    {
        return Format(time, "g");
    }

    public static string Date(DateTimeOffset time)
    {
        return Format(time, "d");
    }

    public static string CategoryName(IncomeCategory category)
    {
        return category switch
        {
            IncomeCategory.PlanetaryIndustry => T("Planetare Industrie", "Planetary industry"),
            IncomeCategory.Ratting => "Ratting",
            IncomeCategory.Incursions => "Incursions",
            IncomeCategory.Loot => "Loot",
            IncomeCategory.Mining => "Mining",
            IncomeCategory.Salvage => "Salvage",
            IncomeCategory.Hacking => "Hacking",
            IncomeCategory.TradeProfit => Trading,
            IncomeCategory.Industry => T("Industrie", "Industry"),
            IncomeCategory.LoyaltyStore => T("LP-Store", "LP store"),
            IncomeCategory.Service => T("Dienstleistung", "Services"),
            IncomeCategory.Misc => T("Sonstiges", "Miscellaneous"),
            IncomeCategory.OpeningStockSale => T("Verkauf von Startbestand", "Opening stock sales"),
            IncomeCategory.Resale => T("Weiterverkauf eigener Käufe", "Resale of own purchases"),
            _ => category.ToString(),
        };
    }

    public static string JournalCategoryName(JournalCategory category)
    {
        return category switch
        {
            JournalCategory.EssRealized => T("ESS-Auszahlung", "ESS payout"),
            JournalCategory.RattingBounty => T("Kopfgeld", "Bounty"),
            JournalCategory.RattingTax => T("Kopfgeld-Steuer", "Bounty tax"),
            JournalCategory.InternalTransfer => T("Interner Transfer", "Internal transfer"),
            JournalCategory.TransferUnresolved => T("Transfer (ungeklärt)", "Transfer (unresolved)"),
            JournalCategory.DonationGiven => T("Spende", "Donation"),
            JournalCategory.ContractEscrow => T("Vertragssicherheit", "Contract collateral"),
            JournalCategory.MarketEscrow => T("Kauforder-Escrow", "Buy-order escrow"),
            JournalCategory.LoyaltyStorePayment => T("LP-Store-Kauf", "LP store purchase"),
            JournalCategory.FreelanceReward => T("Freelance-Belohnung", "Freelance reward"),
            JournalCategory.FreelanceTax => T("Freelance-Steuer", "Freelance tax"),
            JournalCategory.NpcReward => T("NPC-Belohnung", "NPC reward"),
            JournalCategory.NpcRewardTax => T("Steuer auf NPC-Belohnung", "NPC reward tax"),
            JournalCategory.IncursionPayout => T("Incursion-Auszahlung", "Incursion payout"),
            JournalCategory.IncursionTax => T("Steuer auf Incursion-Auszahlung", "Incursion payout tax"),
            JournalCategory.MarketTransaction => T("Marktbuchung", "Market transaction"),
            JournalCategory.BrokerFee => T("Maklergebühr", "Broker fee"),
            JournalCategory.SalesTax => T("Verkaufssteuer", "Sales tax"),
            JournalCategory.PocoTax => T("POCO-Steuer", "POCO tax"),
            JournalCategory.PlanetaryConstruction => T("Koloniebau", "Colony construction"),
            JournalCategory.IndustryFee => T("Industriegebühr", "Industry fee"),
            JournalCategory.CorporationTax => T("Corp-Steuer", "Corporation tax"),
            JournalCategory.FeeRefund => T("Erstattete Maklergebühr", "Refunded broker fee"),
            JournalCategory.Unclassified => T("Nicht klassifiziert", "Unclassified"),
            _ => T("Nicht belegt", "Unvalidated"),
        };
    }
}
