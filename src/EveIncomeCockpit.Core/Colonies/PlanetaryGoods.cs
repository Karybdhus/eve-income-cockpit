using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Colonies;

/// <summary>
/// Planetary resources and commodities (P0 to P4). Bought units of them feed the user's own factories or top up a
/// short extraction, so they are never trade stock: what industry jobs use is their material cost, the rest a cost of
/// planetary industry when bought.
/// </summary>
public static class PlanetaryGoods
{
    public static bool Is(ItemType? type)
    {
        return type?.CategoryId is EveIds.CategoryPlanetaryResources or EveIds.CategoryPlanetaryCommodities;
    }
}

/// <summary>Planetary goods bought from someone else; <see cref="Cost"/> is null when no price splits a mixed contract.</summary>
public sealed record PlanetaryPurchase(int TypeId, long Quantity, decimal? Cost, DateTimeOffset At);
