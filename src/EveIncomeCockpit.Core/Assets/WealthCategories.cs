namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Sorts an item type into a wealth slice. An unknown type is "other", never dropped.
/// </summary>
public static class WealthCategories
{
    private static readonly HashSet<int> ModuleCategories =
    [
        EveIds.CategoryModule,
        EveIds.CategoryDrone,
        EveIds.CategorySubsystem,
        EveIds.CategoryFighter,
    ];

    private static readonly HashSet<int> RawMaterialCategories =
    [
        EveIds.CategoryMaterial,
        EveIds.CategoryAsteroid,
        EveIds.CategoryPlanetaryResources,
        EveIds.CategoryPlanetaryCommodities,
    ];

    public static WealthCategory Of(ItemType? type)
    {
        if (type is null)
        {
            return WealthCategory.Other;
        }

        if (type.CategoryId == EveIds.CategoryShip)
        {
            return WealthCategory.Ships;
        }

        if (ModuleCategories.Contains(type.CategoryId))
        {
            return WealthCategory.Modules;
        }

        return RawMaterialCategories.Contains(type.CategoryId) ? WealthCategory.RawMaterials : WealthCategory.Other;
    }

    public static bool IsModuleLike(ItemType type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return ModuleCategories.Contains(type.CategoryId);
    }
}
