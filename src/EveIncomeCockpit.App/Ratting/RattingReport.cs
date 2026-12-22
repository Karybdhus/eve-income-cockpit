using System.Globalization;

using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Ratting;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Ratting;

/// <summary>
/// Loads the ratting page of a period: bounties, their tax and ESS payouts proven by the journal, escalation sales
/// assigned by hand, loot sold on the
/// market or by contract, the special drops of the period, the special kills by rank and the value of drops still owned.
/// </summary>
public sealed class RattingReport(
    WalletStore wallet,
    CharacterStore characters,
    ContractBook contracts,
    TradingBook trading,
    ProvenanceBook provenance,
    AssetModuleStores stores,
    AssignmentStore assignments,
    TimeProvider clock) : IPeriodReport<RattingReportResult>
{
    private static readonly Dictionary<JournalCategory, RattingIncomeKind> Kinds = new()
    {
        [JournalCategory.RattingBounty] = RattingIncomeKind.Bounty,
        [JournalCategory.RattingTax] = RattingIncomeKind.BountyTax,
        [JournalCategory.EssRealized] = RattingIncomeKind.Ess,
    };

    public TimeProvider Clock => clock;

    /// <summary>Oldest and newest stored journal date, for the month list.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return wallet.JournalRange();
    }

    public RattingReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var known = characters.List();
        var own = known.Select(character => character.EveId).ToHashSet();
        var names = known.ToDictionary(character => character.EveId, character => character.Name);
        var types = stores.Types.All();

        var decided = assignments.All();
        var entries = RattingEntries(period, own, decided);
        var tradingLedger = trading.Load(own);
        var contractLedger = contracts.Load(own, tradingLedger.CoverBySale);
        var incomes = entries.SelectMany(entry => RattingIncome.FromJournal(entry.Entry.Date, entry.Kind, entry.Entry.Amount!.Value, entry.Entry.Tax))
            .Concat(RattingLoot.Of(tradingLedger, contractLedger, types, period, decided))
            .Concat(ConsumedGoods(tradingLedger, types, period))
            .ToList();
        var origin = provenance.Load(own);
        var ranks = new NpcRanks(types, stores.Types.GroupNames());

        return new RattingReportResult(
            RattingBalance.Of(incomes, clock.LocalTimeZone, TimeBuckets.SizeFor(period, incomes.Select(income => income.At), clock.GetUtcNow())),
            entries.Select(entry => new RattingEntryRow(entry.Entry.Date, names.GetValueOrDefault(entry.Entry.OwnerCharacterId, ""), entry.Kind, entry.Entry.Amount!.Value)).ToList(),
            SpecialDrops(origin, period),
            ranks.CountByRank(entries.Where(entry => entry.Kind == RattingIncomeKind.Bounty).Select(entry => entry.Entry)),
            UnsoldDropValue(origin, known.Select(character => character.CharacterId)));
    }

    private static IEnumerable<RattingIncome> ConsumedGoods(TradingLedger ledger, IReadOnlyDictionary<int, ItemType> types, ReportingPeriod period)
    {
        return ledger.ConsumedCostsOf(period)
            .Where(item => ConsumableGoods.CostCategoryOf(types.GetValueOrDefault(item.TypeId)) == IncomeCategory.Ratting)
            .Select(item => new RattingIncome(period.To, RattingIncomeKind.ConsumedGoods, -item.Cost));
    }

    // Only entries the journal proves count, plus the escalation sales the user assigned; unvalidated bounties and ESS
    // stay on the income page's review list.
    private List<(JournalEntry Entry, RattingIncomeKind Kind)> RattingEntries(
        ReportingPeriod period, IReadOnlySet<long> own, IReadOnlyDictionary<(long CharacterId, long RefId), ManualAssignment> decided)
    {
        return wallet.Journal(period.From, period.To)
            .Where(entry => entry.Amount is not null)
            .Select(entry => (Entry: entry, Kind: KindOf(entry, own, decided.GetValueOrDefault((entry.OwnerCharacterId, entry.Id)))))
            .Where(item => item.Kind is not null)
            .OrderByDescending(item => item.Entry.Date)
            .Select(item => (item.Entry, item.Kind!.Value))
            .ToList();
    }

    // A decision of the user replaces the journal's evidence, as on the income page.
    private static RattingIncomeKind? KindOf(JournalEntry entry, IReadOnlySet<long> own, ManualAssignment? assignment)
    {
        if (assignment is not null)
        {
            if (assignment.Kind == AssignmentKind.EscalationSale)
            {
                return RattingIncomeKind.EscalationSale;
            }

            return assignment.Category == IncomeCategory.Loot ? RattingIncomeKind.Loot : null;
        }

        var classification = JournalClassifier.Classify(entry, own);

        return classification.Quality == EvidenceQuality.Measured && Kinds.TryGetValue(classification.Category, out var kind) ? kind : null;
    }

    // Drops that appeared in the period and are not rejected: detected ones count without confirmation.
    private List<DropHighlight> SpecialDrops(ProvenanceLedger origin, ReportingPeriod period)
    {
        var known = stores.Types.All();
        var prices = stores.Prices.Book();
        var drops = origin.Lots.Where(IsRattingDrop).Select(lot => new DropCandidate(lot.TypeId, lot.Quantity, lot.At));

        return drops
            .Where(drop => period.Contains(drop.FirstSeen))
            .Select(drop => (Drop: drop, Type: known.GetValueOrDefault(drop.TypeId), Value: prices.Find(drop.TypeId)?.Price * drop.Quantity))
            .Where(item => RattingHighlights.IsSpecialDrop(item.Type, item.Value))
            .OrderByDescending(item => item.Drop.FirstSeen)
            .Select(item => new DropHighlight(
                item.Drop.FirstSeen,
                item.Type?.Name(UiText.IsGerman) ?? item.Drop.TypeId.ToString(CultureInfo.InvariantCulture),
                item.Drop.Quantity,
                item.Value))
            .ToList();
    }

    private decimal? UnsoldDropValue(ProvenanceLedger origin, IEnumerable<string> characterIds)
    {
        var prices = stores.Prices.Book();
        var kept = Holdings.Trim(origin.Remaining, CurrentHoldings.Of(stores, characterIds));
        var values = kept.Where(IsRattingDrop).Select(lot => prices.Find(lot.TypeId)?.Price * lot.Quantity).ToList();

        return values.Any(value => value is not null) ? values.Sum(value => value ?? 0m) : null;
    }

    // Goods a trader got without a purchase are gifts or direct trades as often as loot, so only shared drops count here.
    private static bool IsRattingDrop(Acquisition lot)
    {
        return lot.Origin == LotOrigin.Drop && lot.Pool == LotPools.Shared;
    }
}
