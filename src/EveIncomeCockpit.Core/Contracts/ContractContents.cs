using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// Sorts the offered items of a contract by CCP's own groups and categories. Ore includes minerals and moon
/// materials, ice includes ice products, salvage includes ancient salvage, hacking covers datacores,
/// decryptors and the lore items of data and relic sites. Only combat drops are loot;
/// anything else CCP files elsewhere is "other". A type the app does not know yet leaves the content unknown.
/// </summary>
public static class ContractContents
{
    private const int GroupMineral = 18;
    private const int GroupIce = 465;
    private const int GroupIceProduct = 423;
    private const int GroupMoonMaterial = 427;
    private const int GroupSalvagedMaterial = 754;
    private const int GroupAncientSalvage = 966;
    private const int GroupDatacore = 333;

    private const int CategoryCharge = 8;
    private const int CategoryDecryptor = 35;

    private static readonly Dictionary<int, ContractContent> ByGroup = new Dictionary<int, ContractContent>()
    {
        [GroupIce] = ContractContent.Ice,
        [GroupIceProduct] = ContractContent.Ice,
        [GroupMineral] = ContractContent.Ore,
        [GroupMoonMaterial] = ContractContent.Ore,
        [GroupSalvagedMaterial] = ContractContent.Salvage,
        [GroupAncientSalvage] = ContractContent.Salvage,
        [GroupDatacore] = ContractContent.Hacking,
    }.Concat(EveIds.HackingLoreGroups.Select(group => KeyValuePair.Create(group, ContractContent.Hacking))).ToDictionary();

    private static readonly Dictionary<int, ContractContent> ByCategory = new()
    {
        [EveIds.CategoryAsteroid] = ContractContent.Ore,
        [EveIds.CategoryPlanetaryResources] = ContractContent.PlanetaryGoods,
        [EveIds.CategoryPlanetaryCommodities] = ContractContent.PlanetaryGoods,
        [EveIds.CategoryShip] = ContractContent.Ships,
        [EveIds.CategoryBlueprint] = ContractContent.Blueprints,
        [CategoryDecryptor] = ContractContent.Hacking,
        [EveIds.CategoryModule] = ContractContent.Loot,
        [CategoryCharge] = ContractContent.Loot,
        [EveIds.CategoryDrone] = ContractContent.Loot,
        [EveIds.CategoryImplant] = ContractContent.Loot,
        [EveIds.CategorySubsystem] = ContractContent.Loot,
        [EveIds.CategoryFighter] = ContractContent.Loot,
    };

    public static ContractContent? Of(IEnumerable<ContractItem> items, Func<int, ItemType?> typeOf)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(typeOf);

        var kinds = new HashSet<ContractContent>();

        foreach (var item in items.Where(item => item.IsIncluded))
        {
            if (typeOf(item.TypeId) is not { } type)
            {
                return null;
            }

            kinds.Add(KindOf(type));
        }

        return kinds.Count switch
        {
            0 => null,
            1 => kinds.Single(),
            _ => ContractContent.Mixed,
        };
    }

    private static ContractContent KindOf(ItemType type)
    {
        if (ByGroup.TryGetValue(type.GroupId, out var byGroup))
        {
            return byGroup;
        }

        return ByCategory.TryGetValue(type.CategoryId, out var byCategory) ? byCategory : ContractContent.Other;
    }
}
