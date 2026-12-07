namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Finds the place an asset really is by following ships and containers upwards. ESI reports a player
/// structure as an "item" location that is not among the character's own assets; it is recognised by its
/// id range. Any other missing parent or a cycle leaves the asset unresolved instead of guessing.
/// </summary>
public static class AssetLocations
{
    // Player structure ids start here; NPC stations, systems and ordinary items stay far below.
    private const long FirstStructureId = 1_000_000_000_000;

    /// <summary>Player structures have ids far above every NPC station and solar system.</summary>
    public static bool IsStructure(long locationId)
    {
        return locationId >= FirstStructureId;
    }

    public static IReadOnlyDictionary<long, AssetPlace> Resolve(IReadOnlyCollection<AssetItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var byId = items.GroupBy(item => item.ItemId).ToDictionary(group => group.Key, group => group.First());
        var places = new Dictionary<long, AssetPlace>();

        foreach (var item in byId.Values)
        {
            if (PlaceOf(item, byId) is { } place)
            {
                places[item.ItemId] = place;
            }
        }

        return places;
    }

    private static AssetPlace? PlaceOf(AssetItem item, Dictionary<long, AssetItem> byId)
    {
        var current = item;
        var visited = new HashSet<long> { item.ItemId };

        while (current.LocationKind == AssetLocationKind.Item)
        {
            if (!byId.TryGetValue(current.LocationId, out var parent))
            {
                return current.LocationId >= FirstStructureId ? new AssetPlace(current.LocationId, PlaceKind.Structure) : null;
            }

            if (!visited.Add(parent.ItemId))
            {
                return null;
            }

            current = parent;
        }

        return current.LocationKind switch
        {
            AssetLocationKind.Station => new AssetPlace(current.LocationId, PlaceKind.Station),
            AssetLocationKind.SolarSystem => new AssetPlace(current.LocationId, PlaceKind.SolarSystem),
            _ => null,
        };
    }
}
