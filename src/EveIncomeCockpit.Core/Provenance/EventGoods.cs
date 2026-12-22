using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Goods that come almost only from events: reward tracks and login gifts, which ESI does not show, or loot of event
/// sites (filaments, paints, snowballs). Neither can be told apart, both cost nothing, so units beyond every lot count
/// as loot/event with any holder (user, 2026-12-22). Bought units keep their purchase.
/// </summary>
public static class EventGoods
{
    private const int CategoryApparel = 30;
    private const int CategorySpecialEditionAssets = 63;
    private const int CategorySkins = 91;
    private const int CategorySkinDesignElements = 2118;

    private static readonly HashSet<int> EventCategories =
        [CategoryApparel, CategorySpecialEditionAssets, CategorySkins, CategorySkinDesignElements];

    /// <summary>
    /// Festival launchers and charges, special edition implants, the limited rarities and cryo tech of recent events,
    /// and filaments, which reward tracks hand out by the dozen.
    /// </summary>
    private static readonly HashSet<int> EventGroups =
    [
        500, 501, 1730, 4843, 4972,
        1979, 4041, 4050, 4087, 4145, 4717, 4743,
    ];

    public static bool Is(ItemType? type)
    {
        return type is not null && (EventCategories.Contains(type.CategoryId) || EventGroups.Contains(type.GroupId));
    }
}
