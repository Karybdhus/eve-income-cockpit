using System.Globalization;

using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Colonies;

namespace EveIncomeCockpit.App.Colonies;

/// <summary>
/// Loads the planetary industry page: the colonies as ESI last reported them, the PI income the period's sales proved
/// (POCO tax deducted), what the factories make by the recipes and their stock, and what the colonies hold, valued at
/// today's price as an estimate.
/// </summary>
public sealed class ColonyReport(
    ColonyStore colonies,
    CharacterStore characters,
    AssetModuleStores stores,
    PlanetSchematicLibrary schematics,
    IncomeReport income,
    TimeProvider clock)
{
    public TimeProvider Clock => clock;

    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return income.StoredRange();
    }

    public ColonyReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var all = colonies.All();
        var now = clock.GetUtcNow();
        var overview = ColonyOverview.Of(all, now);
        var types = stores.Types.All();
        var proven = income.Load(period);
        var production = all.ToDictionary(colony => colony, colony => ColonyProduction.Of(colony, schematics.Current));

        return new ColonyReportResult(
            overview,
            Rows(overview, production, stores.Locations.All(), types),
            Sold(proven.MarketProductionByType, proven.ContractSales, types),
            Stored(types),
            ColonyFactoryReport.Daily(production.Values, now, types, stores.Prices.Book()),
            proven.Summary.Known.TryGetValue(IncomeCategory.PlanetaryIndustry, out var amount) ? amount : null,
            proven.PocoTaxes,
            proven.PlanetaryConstruction)
        {
            HasColonies = all.Count > 0,
            Purchases = proven.PlanetaryPurchases,
            UnpricedPurchases = proven.PlanetaryPurchasesUnpriced,
            Measured = ColonyOutputReport.Daily(proven.PlanetaryOutput, types, stores.Prices.Book()),
        };
    }

    private List<ColonyRow> Rows(
        ColonyOverview overview,
        Dictionary<Colony, ColonyProduction> production,
        IReadOnlyDictionary<long, string> locations,
        IReadOnlyDictionary<int, ItemType> types)
    {
        var names = characters.List().ToDictionary(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture), character => character.Name);

        return overview.Colonies
            .Select(status => new ColonyRow(
                locations.GetValueOrDefault(status.Colony.PlanetId, status.Colony.PlanetId.ToString(CultureInfo.InvariantCulture)),
                names.GetValueOrDefault(status.Colony.CharacterId, status.Colony.CharacterId.ToString(CultureInfo.InvariantCulture)),
                status.Colony.PlanetType,
                status.Colony.UpgradeLevel,
                status,
                status.Colony.LastUpdate)
            {
                Factories = ColonyFactoryReport.Of(production[status.Colony], status.Colony, types),
            })
            .ToList();
    }

    // Market sales of own production after tax and fees plus contract receipts per line; units are only known
    // when every sale of the type went by contract.
    private static List<ProductRow> Sold(IReadOnlyDictionary<int, decimal> market, IReadOnlyList<ContractLineAmount> contracts, IReadOnlyDictionary<int, ItemType> types)
    {
        var sales = market.Select(pair => (TypeId: pair.Key, Units: (long?)null, Amount: pair.Value))
            .Concat(contracts.Select(line => (line.TypeId, Units: (long?)line.Quantity, line.Amount)))
            .Where(sale => ContractIncomeCategories.Of(types.GetValueOrDefault(sale.TypeId)) == IncomeCategory.PlanetaryIndustry);

        return sales.GroupBy(sale => sale.TypeId)
            .Select(group => new ProductRow(NameOf(types, group.Key),
                group.All(sale => sale.Units is not null) ? group.Sum(sale => sale.Units!.Value) : null, group.Sum(sale => sale.Amount)))
            .OrderByDescending(row => row.Value)
            .ToList();
    }

    // What the latest asset scans of all characters hold of planetary goods. A colony's own storage is left out:
    // ESI only reports it as of the colony's last update, which is far from what lies there now.
    private List<ProductRow> Stored(IReadOnlyDictionary<int, ItemType> types)
    {
        var prices = stores.Prices.Book();
        var held = characters.List()
            .SelectMany(character => stores.Assets.CurrentItems(character.CharacterId))
            .Where(item => ContractIncomeCategories.Of(types.GetValueOrDefault(item.TypeId)) == IncomeCategory.PlanetaryIndustry)
            .GroupBy(item => item.TypeId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity));

        return held
            .Select(pair => new ProductRow(NameOf(types, pair.Key), pair.Value, prices.Find(pair.Key)?.Price * pair.Value))
            .OrderByDescending(row => row.Value ?? -1m)
            .ThenByDescending(row => row.Units)
            .ToList();
    }

    internal static string NameOf(IReadOnlyDictionary<int, ItemType> types, int typeId)
    {
        return types.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : typeId.ToString(CultureInfo.InvariantCulture);
    }
}
