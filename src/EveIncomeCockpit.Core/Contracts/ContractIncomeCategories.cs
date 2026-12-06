using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// The rule-based assumption which activity a sold item came from, by its CCP group and category.
/// An item type is no proof of origin: the result is always shown as an assumption, and module 4 replaces
/// it with proven origins. A type the app does not know stays unassigned instead of becoming Misc.
/// </summary>
public static class ContractIncomeCategories
{
    private const int GroupIceProduct = 423;
    private const int GroupMoonMaterial = 427;

    // Gas sits in the celestial category, not with ore and ice, so it needs its own groups to count as mining.
    private const int GroupHarvestableCloud = 711;
    private const int GroupCompressedGas = 4168;
    private const int GroupDatacore = 333;
    private const int GroupSalvagedMaterial = 754;
    private const int GroupAncientSalvage = 966;
    private const int GroupDecryptor = 1304;
    private const int CategoryCharge = 8;

    // Commodities a ratter sells are mostly loot: insignias, data, databases, components; event items likewise.
    private const int CategoryCommodity = 17;
    private const int CategorySpecialEditionAssets = 63;

    private static readonly Dictionary<int, IncomeCategory> ByGroup = new Dictionary<int, IncomeCategory>()
    {
        [GroupIceProduct] = IncomeCategory.Mining,
        [GroupMoonMaterial] = IncomeCategory.Mining,
        [GroupHarvestableCloud] = IncomeCategory.Mining,
        [GroupCompressedGas] = IncomeCategory.Mining,
        [GroupSalvagedMaterial] = IncomeCategory.Salvage,
        [GroupAncientSalvage] = IncomeCategory.Hacking,
        [GroupDatacore] = IncomeCategory.Hacking,
        [GroupDecryptor] = IncomeCategory.Hacking,
    }.Concat(EveIds.HackingLoreGroups.Select(group => KeyValuePair.Create(group, IncomeCategory.Hacking))).ToDictionary();

    private static readonly Dictionary<int, IncomeCategory> ByCategory = new()
    {
        [EveIds.CategoryAsteroid] = IncomeCategory.Mining,
        [EveIds.CategoryPlanetaryResources] = IncomeCategory.PlanetaryIndustry,
        [EveIds.CategoryPlanetaryCommodities] = IncomeCategory.PlanetaryIndustry,
        [EveIds.CategoryShip] = IncomeCategory.Loot,
        [EveIds.CategoryModule] = IncomeCategory.Loot,
        [CategoryCharge] = IncomeCategory.Loot,
        [EveIds.CategoryDrone] = IncomeCategory.Loot,
        [EveIds.CategoryImplant] = IncomeCategory.Loot,
        [EveIds.CategorySubsystem] = IncomeCategory.Loot,
        [EveIds.CategoryFighter] = IncomeCategory.Loot,
        [CategoryCommodity] = IncomeCategory.Loot,
        [CategorySpecialEditionAssets] = IncomeCategory.Loot,
    };

    public static IncomeCategory? Of(ItemType? type)
    {
        if (type is null)
        {
            return null;
        }

        if (ByGroup.TryGetValue(type.GroupId, out var byGroup))
        {
            return byGroup;
        }

        return ByCategory.TryGetValue(type.CategoryId, out var byCategory) ? byCategory : IncomeCategory.Misc;
    }
}
