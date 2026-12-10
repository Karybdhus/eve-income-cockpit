using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.Assets;

/// <summary>
/// Turns one character's stored assets into named list rows: item name in the UI language, the outer
/// place, the ship or container it sits in, its value and whether it is a prime piece.
/// </summary>
public sealed class AssetListBuilder(
    IReadOnlyDictionary<int, ItemType> types,
    IReadOnlyDictionary<long, string> placeNames,
    PriceBook prices,
    decimal threshold)
{
    public IEnumerable<AssetListRow> Rows(string characterId, string characterName, IReadOnlyList<AssetItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var places = AssetLocations.Resolve(items);
        var byId = items.GroupBy(item => item.ItemId).ToDictionary(group => group.Key, group => group.First());

        foreach (var item in items)
        {
            var type = types.GetValueOrDefault(item.TypeId);
            var stack = AssetValuation.IsBlueprint(item, type) ? null : AssetValuation.StackValue(item, prices);
            var value = stack is { } known ? AssetValuation.RoundToCents(known.Exact) : (decimal?)null;
            var place = places.GetValueOrDefault(item.ItemId);

            yield return new AssetListRow(
                characterId,
                characterName,
                TypeName(item.TypeId),
                item.Quantity,
                PlaceName(place),
                place?.LocationId,
                ContainerName(item, byId),
                WealthCategories.Of(type),
                stack is null ? null : prices.Find(item.TypeId)?.Price,
                value,
                stack?.Source == PriceSource.CcpAverage,
                item.IsBlueprintCopy,
                AssetValuation.IsBlueprint(item, type) && !item.IsBlueprintCopy,
                PrimePieces.IsPrime(item, type, value, threshold));
        }
    }

    private string TypeName(int typeId)
    {
        return types.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : UiText.UnknownType(typeId);
    }

    private string PlaceName(AssetPlace? place)
    {
        if (place is null)
        {
            return UiText.UnknownPlace;
        }

        return placeNames.TryGetValue(place.LocationId, out var name) ? name : UiText.UnnamedPlace(place.Kind, place.LocationId);
    }

    // The ship or container directly holding the item, with the slot for fitted modules.
    private string ContainerName(AssetItem item, Dictionary<long, AssetItem> byId)
    {
        if (item.LocationKind != AssetLocationKind.Item || !byId.TryGetValue(item.LocationId, out var parent))
        {
            return "";
        }

        return TypeName(parent.TypeId) + " · " + UiText.SlotName(item.LocationFlag);
    }
}
