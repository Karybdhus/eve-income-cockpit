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
/// (POCO tax deducted) and what the colonies hold, valued at today's price as an estimate.
/// </summary>
public sealed class ColonyReport(ColonyStore colonies, CharacterStore characters, AssetModuleStores stores, IncomeReport income, TimeProvider clock)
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
        var overview = ColonyOverview.Of(all, clock.GetUtcNow());
        var types = stores.Types.All();
        var proven = income.Load(period);

        return new ColonyReportResult(
            overview,
            Rows(overview, stores.Locations.All()),
            Sold(proven.MarketProductionByType, types),
            Stored(overview, types),
            proven.Summary.Known.TryGetValue(IncomeCategory.PlanetaryIndustry, out var amount) ? amount : null,
            proven.PocoTaxes,
            proven.PlanetaryConstruction)
        {
            HasColonies = all.Count > 0,
        };
    }

    private List<ColonyRow> Rows(ColonyOverview overview, IReadOnlyDictionary<long, string> locations)
    {
        var names = characters.List().ToDictionary(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture), character => character.Name);

        return overview.Colonies
            .Select(status => new ColonyRow(
                locations.GetValueOrDefault(status.Colony.PlanetId, status.Colony.PlanetId.ToString(CultureInfo.InvariantCulture)),
                names.GetValueOrDefault(status.Colony.CharacterId, status.Colony.CharacterId.ToString(CultureInfo.InvariantCulture)),
                status.Colony.PlanetType,
                status.Colony.UpgradeLevel,
                status,
                status.Colony.LastUpdate))
            .ToList();
    }

    private static List<ProductRow> Sold(IReadOnlyDictionary<int, decimal> byType, IReadOnlyDictionary<int, ItemType> types)
    {
        return byType
            .Where(pair => ContractIncomeCategories.Of(types.GetValueOrDefault(pair.Key)) == IncomeCategory.PlanetaryIndustry)
            .Select(pair => new ProductRow(NameOf(types, pair.Key), null, pair.Value))
            .OrderByDescending(row => row.Value)
            .ToList();
    }

    private List<ProductRow> Stored(ColonyOverview overview, IReadOnlyDictionary<int, ItemType> types)
    {
        var prices = stores.Prices.Book();

        return overview.StoredByType
            .Select(pair => new ProductRow(NameOf(types, pair.Key), pair.Value, prices.Find(pair.Key)?.Price * pair.Value))
            .OrderByDescending(row => row.Value ?? -1m)
            .ThenByDescending(row => row.Units)
            .ToList();
    }

    private static string NameOf(IReadOnlyDictionary<int, ItemType> types, int typeId)
    {
        return types.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : typeId.ToString(CultureInfo.InvariantCulture);
    }
}
