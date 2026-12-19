using System.Globalization;

using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Industry;

/// <summary>
/// Loads the industry page of a period: the result of sold output, the job list with each output's cost, the
/// blueprint library with the NPC value of each original and the value of output still owned. Structure profiles are edited through <see cref="Structures"/>.
/// </summary>
public sealed class IndustryReport(
    WalletStore wallet, CharacterStore characters, ContractBook contracts, TradingBook trading, IndustryStores industry, AssetModuleStores stores, TimeProvider clock,
    BlueprintNpcPrices npcPrices) : IPeriodReport<IndustryReportResult>
{
    public TimeProvider Clock => clock;

    public StructureProfileStore Structures => industry.Structures;

    /// <summary>Oldest and newest stored journal date, for the month list.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return wallet.JournalRange();
    }

    public IndustryReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var known = characters.List();
        var own = known.Select(character => character.EveId).ToHashSet();
        var names = known.ToDictionary(character => character.CharacterId, character => character.Name, StringComparer.Ordinal);
        var types = stores.Types.All();
        string TypeName(int typeId) => types.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : typeId.ToString(CultureInfo.InvariantCulture);
        var places = stores.Locations.All();
        string FacilityName(long id) => places.TryGetValue(id, out var name) ? name : id.ToString(CultureInfo.InvariantCulture);

        var tradingLedger = trading.Load(own);
        var contractLedger = contracts.Load(own, tradingLedger.CoverBySale);
        var journal = wallet.Journal(period.From, period.To).Select(entry => (entry, JournalClassifier.Classify(entry, own))).ToList();
        var contractShares = journal.SelectMany(item => contractLedger.IncomeOf(item.entry)?.Shares ?? []);
        var balance = IndustryBalance.Of(tradingLedger.Sales, contractShares, journal, tradingLedger.ProductionJobIds, tradingLedger.CancelledLossOf(period), period);
        var (unsoldValue, unsoldCost) = Unsold(tradingLedger, known.Select(character => character.CharacterId));

        return new IndustryReportResult(
            balance,
            balance.Products.Select(product => new ProductRow(product, TypeName(product.TypeId))).ToList(),
            JobRows(tradingLedger, names, TypeName, FacilityName),
            Library(names, TypeName),
            unsoldValue,
            unsoldCost);
    }

    /// <summary>Facilities seen in jobs, newest first, for the structure profile editor.</summary>
    public IReadOnlyList<FacilityChoice> Facilities()
    {
        var places = stores.Locations.All();
        var facts = stores.Locations.StructureFacts();
        var securities = stores.Locations.Securities();
        string PlaceName(long id) => places.TryGetValue(id, out var name) ? name : id.ToString(CultureInfo.InvariantCulture);

        return industry.Jobs.All()
            .OrderByDescending(stored => stored.Job.Schedule.Start)
            .Select(stored => stored.Job.Place.StationId)
            .Distinct()
            .Select(id => new FacilityChoice(id, PlaceName(id))
            {
                Setup = facts.TryGetValue(id, out var structure)
                    ? new FacilitySetup(structure.TypeId, StructureTypeName(structure.TypeId), PlaceName(structure.SolarSystemId),
                        securities.TryGetValue(structure.SolarSystemId, out var security) ? security : null)
                    : null,
            })
            .ToList();
    }

    private string StructureTypeName(int? typeId)
    {
        if (typeId is not { } id)
        {
            return UiText.NotFetched;
        }

        return StructureBonus.TypeName(id)
            ?? (stores.Types.All().TryGetValue(id, out var type) ? type.Name(UiText.IsGerman) : id.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Product type ids for a comma list of English or German names; names no known type has are returned apart.</summary>
    public (IReadOnlyList<int> TypeIds, IReadOnlyList<string> Unknown) ResolveProducts(string names)
    {
        ArgumentNullException.ThrowIfNull(names);

        var byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var type in stores.Types.All().Values)
        {
            byName.TryAdd(type.NameEnglish, type.TypeId);
            byName.TryAdd(type.NameGerman, type.TypeId);
        }

        var wanted = names.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return (wanted.Where(byName.ContainsKey).Select(name => byName[name]).Distinct().ToList(), wanted.Where(name => !byName.ContainsKey(name)).ToList());
    }

    public string ProductNames(IEnumerable<int> typeIds)
    {
        var types = stores.Types.All();

        return string.Join(", ", typeIds.Select(id => types.TryGetValue(id, out var type) ? type.Name(UiText.IsGerman) : id.ToString(CultureInfo.InvariantCulture)));
    }

    private static List<IndustryJobRow> JobRows(TradingLedger ledger, IReadOnlyDictionary<string, string> names, Func<int, string> typeName, Func<long, string> facilityName)
    {
        var steps = ledger.Industry;
        var outputs = steps.Outputs.ToDictionary(lot => lot.SourceId, StringComparer.Ordinal);

        return steps.Jobs
            .OrderByDescending(job => job.Schedule.Start)
            .Select(job =>
            {
                var facts = steps.Facts[job.JobId];
                var output = outputs.GetValueOrDefault("job:" + job.JobId.ToString(CultureInfo.InvariantCulture));
                var unitCost = output?.Production?.Total(ledger.CoverBySale) / output?.Quantity;

                return new IndustryJobRow(
                    job,
                    names.GetValueOrDefault(job.InstallerId.ToString(CultureInfo.InvariantCulture), ""),
                    job.ProductTypeId is { } product ? typeName(product) : typeName(job.Blueprint.TypeId),
                    facilityName(job.Place.StationId),
                    facts.Fees,
                    unitCost,
                    JobCosting.StateOf(job, facts))
                {
                    DefaultStructure = facts.DefaultStructure,
                };
            })
            .ToList();
    }

    private List<BlueprintRow> Library(IReadOnlyDictionary<string, string> names, Func<int, string> typeName)
    {
        return industry.Blueprints.All()
            .SelectMany(library => library.Value.Select(blueprint => new BlueprintRow(blueprint, typeName(blueprint.TypeId), names.GetValueOrDefault(library.Key, ""))
            {
                NpcValue = NpcValueOf(blueprint),
            }))
            .OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenByDescending(row => row.Blueprint.MaterialEfficiency)
            .ToList();
    }

    // Copies have no NPC value; neither has an original no NPC sells.
    private decimal? NpcValueOf(OwnedBlueprint blueprint)
    {
        if (blueprint.IsCopy || !npcPrices.Current.TryGetValue(blueprint.TypeId, out var price))
        {
            return null;
        }

        return price;
    }

    private (decimal? Value, decimal? Cost) Unsold(TradingLedger ledger, IEnumerable<string> characterIds)
    {
        var prices = stores.Prices.Book();
        var kept = Holdings.Trim(ledger.UnusedLots, CurrentHoldings.Of(stores, characterIds)).Where(lot => lot.Origin == LotOrigin.Industry).ToList();
        var values = kept.Select(lot => prices.Find(lot.TypeId)?.Price * lot.Quantity).ToList();
        // Nothing left over is worth 0; left-over output without any price stays unknown.
        var value = kept.Count == 0 || values.Any(item => item is not null) ? values.Sum(item => item ?? 0m) : (decimal?)null;
        var cost = kept.TrueForAll(lot => lot.UnitCost is not null) ? kept.Sum(lot => lot.UnitCost!.Value * lot.Quantity) : (decimal?)null;

        return (value, cost);
    }
}
