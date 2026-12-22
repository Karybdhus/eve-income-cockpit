using System.Globalization;

using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Incursions;
using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Income;

/// <summary>
/// Loads the journal of a period, classifies every entry against the user's own characters and
/// summarises income, fees and unassigned money. Used by the overview and the income page.
/// </summary>
public sealed class IncomeReport(
    WalletStore wallet,
    CharacterStore characters,
    AssignmentStore assignments,
    SyncRunStore syncRuns,
    ContractBook contracts,
    TradingBook trading,
    ItemTypeStore types,
    TimeProvider clock) : IPeriodReport<IncomeReportResult>
{
    public TimeProvider Clock => clock;

    /// <summary>Oldest and newest stored journal date, for the month list.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return wallet.JournalRange();
    }

    public IncomeReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        return Summarize(period, Prepare());
    }

    /// <summary>Several periods on one load of the books, such as a period and the one before it.</summary>
    public IReadOnlyList<IncomeReportResult> Load(IReadOnlyList<ReportingPeriod> periods)
    {
        ArgumentNullException.ThrowIfNull(periods);

        var inputs = Prepare();

        return periods.Select(period => Summarize(period, inputs)).ToList();
    }

    private IncomeInputs Prepare()
    {
        var known = characters.List();
        var ownIds = known.Select(character => character.EveId).ToHashSet();
        var tradingLedger = trading.Load(ownIds);

        return new IncomeInputs(
            known,
            ownIds,
            assignments.All(),
            tradingLedger,
            contracts.Load(ownIds, tradingLedger.CoverBySale),
            tradingLedger.FeeRefunds.Select(refund => (refund.OwnerCharacterId, refund.JournalRefId)).ToHashSet());
    }

    private IncomeReportResult Summarize(ReportingPeriod period, IncomeInputs inputs)
    {
        var (known, ownIds, decided, tradingLedger, ledger, refunds) = inputs;
        var names = known.ToDictionary(character => character.CharacterId, character => character.Name);
        ManualAssignment? AssignmentOf(JournalEntry entry) => decided.GetValueOrDefault((entry.OwnerCharacterId, entry.Id));

        var details = new EntryDetails(types.All(), wallet.TradedItems(period.From, period.To), ledger);
        var journal = wallet.Journal(period.From, period.To);
        var incursionTaxes = IncursionTaxes.Paired(journal);
        var saleOrigins = SaleOrigins(tradingLedger, period);
        var entries = journal
            .Select(entry => new ClassifiedEntry(
                entry, Classify(entry, ownIds, refunds, incursionTaxes), NameOf(entry, names), AssignmentOf(entry), ledger.IncomeOf(entry))
            {
                Detail = details.Of(entry),
                IsBetweenOwnCharacters = IsBetweenOwn(entry, ownIds),
                SaleOrigin = entry.ContextIdType == "market_transaction_id" && entry.ContextId is { } sold
                    ? saleOrigins.GetValueOrDefault((entry.OwnerCharacterId, sold))
                    : null,
            })
            .ToList();
        var shares = entries.Select(item => (item.Entry, item.Shares)).ToList();

        var balance = tradingLedger.BalanceOf(period);

        var industryRunning = IndustryRunningCosts.Of(entries.Select(item => (item.Entry, item.Classification)), tradingLedger.ProductionJobIds)
            + tradingLedger.CancelledLossOf(period).Amount;

        var measured = entries.Select(item => (item.Entry, item.Classification)).ToList();
        var pocoTaxes = WalletCosts.Measured(measured, JournalCategory.PocoTax);
        var construction = WalletCosts.Measured(measured, JournalCategory.PlanetaryConstruction);
        var planetaryBought = tradingLedger.PlanetaryPurchases.Where(purchase => period.Contains(purchase.At)).ToList();
        var planetaryCost = -planetaryBought.Sum(purchase => purchase.Cost ?? 0m);
        var summary = WithConsumedGoods(WithIndustryRunningCosts(WithMarketSales(WalletIncome.Summarize(shares), balance), industryRunning), tradingLedger.ConsumedCostsOf(period));
        summary = WithCost(summary, IncomeCategory.Loot, tradingLedger.StoreLootOf(period).Sum(loot => loot.Value));
        summary = WithCost(summary, IncomeCategory.PlanetaryIndustry, pocoTaxes + construction + planetaryCost) with
        {
            SharedCosts = balance.CourierRewards,
        };

        var isCovered = JournalCoverage.Covers(period, wallet.OldestJournalEntryPerCharacter());

        if (isCovered)
        {
            summary = summary.WithEveryCategory();
        }

        return new IncomeReportResult(period, summary, entries)
        {
            IsCovered = isCovered,
            FeesAndTaxes = WalletCosts.FeesAndTaxes(measured),
            PocoTaxes = pocoTaxes,
            PlanetaryConstruction = construction,
            PlanetaryPurchases = planetaryCost,
            PlanetaryPurchasesUnpriced = planetaryBought.Count(purchase => purchase.Cost is null),
            PlanetaryOutput = PlanetaryOutput.Of(tradingLedger.PlanetaryLevels, period.From, period.To),
            MarketProductionByType = balance.ProductionByType,
            SalesWithUnknownProfit = balance.SalesWithUnknownProfit,
            UnknownProfitRevenue = balance.UnknownProfitRevenue,
            ContractSales = entries.Where(item => item.Assignment is null && item.Contract is not null).SelectMany(item => item.Contract!.Lines).ToList(),
            UnassignedByType = WalletIncome.UnassignedByType(shares),
            WalletBalance = TotalBalance(known),
            CharacterCount = known.Count(character => character.IsConnected),
            LastCompleteSync = known.Select(character => syncRuns.LastCompleteSync(character.CharacterId)).Max(),
        };
    }

    // A GM refund of a broker fee corrects that fee; without the pairing it would wait for review as unexplained money.
    // A corporate reward tax names no payout: only its pairing with an incursion payout makes it incursion tax.
    private static JournalClassification Classify(
        JournalEntry entry, IReadOnlySet<long> ownIds, HashSet<(long, long)> refunds, IReadOnlySet<(long, long)> incursionTaxes)
    {
        var key = (entry.OwnerCharacterId, entry.Id);

        if (refunds.Contains(key))
        {
            return JournalClassification.Measured(JournalCategory.FeeRefund);
        }

        return incursionTaxes.Contains(key)
            ? JournalClassification.Measured(JournalCategory.IncursionTax)
            : JournalClassifier.Classify(entry, ownIds);
    }

    // Market sales by origin: trading profit of the purchased units minus running broker fees, opening stock as its own
    // category, drops as loot and own production by item type (an unknown type stays unassigned). Without any market
    // sale in the period trade income stays unknown instead of becoming 0. Payments the user assigned to trading (such
    // as a refunded fee) are added, never overwritten.
    private IncomeSummary WithMarketSales(IncomeSummary summary, TradingBalance balance)
    {
        if (balance.RevenueByKind.Count == 0)
        {
            return summary;
        }

        var known = new Dictionary<IncomeCategory, decimal>(summary.Known);
        var unassigned = summary.Unassigned;

        void Add(IncomeCategory category, decimal amount)
        {
            known[category] = known.GetValueOrDefault(category) + amount;
        }

        Add(IncomeCategory.TradeProfit, balance.TradeProfit);
        AddIfAny(balance.ProfitFromOpeningStock, amount => Add(IncomeCategory.OpeningStockSale, amount));
        AddIfAny(balance.DropProfit, amount => Add(IncomeCategory.Loot, amount));
        AddIfAny(balance.IndustryProfit, amount => Add(IncomeCategory.Industry, amount));
        AddIfAny(balance.StoreProfit, amount => Add(IncomeCategory.LoyaltyStore, amount));
        AddIfAny(balance.ResaleProfit, amount => Add(IncomeCategory.Resale, amount));

        var typeOf = types.All();

        foreach (var (typeId, amount) in balance.ProductionByType)
        {
            if (ContractIncomeCategories.Of(typeOf.GetValueOrDefault(typeId)) is { } category)
            {
                Add(category, amount);
            }
            else
            {
                unassigned += amount;
            }
        }

        return summary with { Known = known, Unassigned = unassigned };
    }

    // Research, copying, invention and cancelled jobs (fees and lost materials) reduce industry income on their day, with or without a sale.
    private static IncomeSummary WithIndustryRunningCosts(IncomeSummary summary, decimal runningCosts)
    {
        return WithCost(summary, IncomeCategory.Industry, runningCosts);
    }

    // A running cost of an activity (such as POCO tax for planetary industry) reduces that category on its day, with or without a sale;
    // a positive amount (dropped recipe items a store purchase used up) adds to it.
    private static IncomeSummary WithCost(IncomeSummary summary, IncomeCategory category, decimal cost)
    {
        if (cost == 0m)
        {
            return summary;
        }

        var known = new Dictionary<IncomeCategory, decimal>(summary.Known);
        known[category] = known.GetValueOrDefault(category) + cost;

        return summary with { Known = known };
    }

    // Bought gate keys and filaments used up in sites are the cost of that activity, on the day the loss was seen.
    private IncomeSummary WithConsumedGoods(IncomeSummary summary, IReadOnlyList<(int TypeId, decimal Cost)> consumed)
    {
        if (consumed.Count == 0)
        {
            return summary;
        }

        var typeOf = types.All();
        var known = new Dictionary<IncomeCategory, decimal>(summary.Known);

        foreach (var (typeId, cost) in consumed)
        {
            if (ConsumableGoods.CostCategoryOf(typeOf.GetValueOrDefault(typeId)) is { } category)
            {
                known[category] = known.GetValueOrDefault(category) - cost;
            }
        }

        return summary with { Known = known };
    }

    private static void AddIfAny(decimal amount, Action<decimal> add)
    {
        if (amount != 0m)
        {
            add(amount);
        }
    }

    // Unknown when no character has a stored balance yet; a missing balance is never counted as 0.
    private decimal? TotalBalance(IReadOnlyList<CharacterRecord> known)
    {
        var balances = known.Select(character => wallet.LatestBalance(character.CharacterId)).Where(balance => balance is not null).ToList();

        return balances.Count == 0 ? null : balances.Sum();
    }

    private Dictionary<(long OwnerCharacterId, long TransactionId), IncomeCategory?> SaleOrigins(TradingLedger ledger, ReportingPeriod period)
    {
        var typeOf = types.All();

        return ledger.Sales
            .Where(result => period.Contains(result.Sale.Date))
            .ToDictionary(
                result => (result.Sale.OwnerCharacterId, result.Sale.TransactionId),
                result => MarketSaleCategory.Of(result, typeOf.GetValueOrDefault(result.Sale.TypeId)));
    }

    private static bool IsBetweenOwn(JournalEntry entry, HashSet<long> ownIds)
    {
        return entry.FirstPartyId is { } first && ownIds.Contains(first) && entry.SecondPartyId is { } second && ownIds.Contains(second);
    }

    private static string NameOf(JournalEntry entry, Dictionary<string, string> names)
    {
        var id = entry.OwnerCharacterId.ToString(CultureInfo.InvariantCulture);

        return names.TryGetValue(id, out var name) ? name : id;
    }

    // The books every period of one load shares: loading trading and contracts is the expensive part.
    private sealed record IncomeInputs(
        IReadOnlyList<CharacterRecord> Known,
        HashSet<long> OwnIds,
        IReadOnlyDictionary<(long CharacterId, long RefId), ManualAssignment> Decided,
        TradingLedger Trading,
        ContractLedger Contracts,
        HashSet<(long, long)> Refunds);
}
