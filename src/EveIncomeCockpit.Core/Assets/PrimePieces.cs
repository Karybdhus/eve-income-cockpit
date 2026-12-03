namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Decides which assets the asset list shows by default: ships, rare modules (faction, officer, deadspace,
/// abyssal), implants (not boosters), skill injectors, blueprint originals, and any stack worth at least the
/// user's threshold. Everything else stays stored and counted, only hidden until "show all" is chosen.
/// </summary>
public static class PrimePieces
{
    public const decimal DefaultThreshold = 100_000_000m;

    private static readonly HashSet<int> RareMetaGroups =
    [
        EveIds.MetaGroupFaction,
        EveIds.MetaGroupOfficer,
        EveIds.MetaGroupDeadspace,
        EveIds.MetaGroupAbyssal,
    ];

    public static bool IsPrime(AssetItem item, ItemType? type, decimal? stackValue, decimal threshold)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (stackValue >= threshold)
        {
            return true;
        }

        return type is not null && IsPrimeByKind(item, type);
    }

    private static bool IsPrimeByKind(AssetItem item, ItemType type)
    {
        return type.CategoryId switch
        {
            EveIds.CategoryShip => true,
            EveIds.CategoryImplant => type.GroupId != EveIds.GroupBooster,
            EveIds.CategoryBlueprint => !item.IsBlueprintCopy,
            _ => IsRareModule(type) || IsSkillInjector(type),
        };
    }

    public static bool IsRareModule(ItemType type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return WealthCategories.IsModuleLike(type) && type.MetaGroupId is { } metaGroup && RareMetaGroups.Contains(metaGroup);
    }

    private static bool IsSkillInjector(ItemType type)
    {
        return type.TypeId is EveIds.TypeLargeSkillInjector or EveIds.TypeSmallSkillInjector;
    }
}
