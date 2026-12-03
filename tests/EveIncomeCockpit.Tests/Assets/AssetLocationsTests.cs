using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class AssetLocationsTests
{
    [Fact]
    public void Fitted_and_nested_items_resolve_to_the_station_of_their_ship()
    {
        AssetItem[] items =
        [
            AssetSamples.InStation(1, 587, 1),
            AssetSamples.Inside(2, 2048, 1, "HiSlot0"),
            AssetSamples.Inside(3, 3467, 1, "Cargo"),
            AssetSamples.Inside(4, 34, 3, "Unlocked", 10),
        ];

        var places = AssetLocations.Resolve(items);

        Assert.All(items, item => Assert.Equal(new AssetPlace(EveIds.StationJita44, PlaceKind.Station), places[item.ItemId]));
    }

    [Fact]
    public void Items_in_a_player_structure_resolve_to_the_structure()
    {
        const long structureId = 1_035_466_617_946;
        AssetItem[] items = [AssetSamples.Inside(1, 587, structureId, "Hangar"), AssetSamples.Inside(2, 2048, 1, "HiSlot0")];

        var places = AssetLocations.Resolve(items);

        Assert.Equal(new AssetPlace(structureId, PlaceKind.Structure), places[2]);
    }

    [Fact]
    public void Missing_parents_and_cycles_stay_unresolved()
    {
        AssetItem[] items =
        [
            AssetSamples.Inside(1, 34, 999, "Cargo"),
            AssetSamples.Inside(2, 34, 3, "Cargo"),
            AssetSamples.Inside(3, 34, 2, "Cargo"),
        ];

        var places = AssetLocations.Resolve(items);

        Assert.Empty(places);
    }

    [Fact]
    public void Items_in_space_resolve_to_the_solar_system()
    {
        var item = new AssetItem(1, 587, 30000142, AssetLocationKind.SolarSystem, "AutoFit", 1, true, false);

        var places = AssetLocations.Resolve([item]);

        Assert.Equal(PlaceKind.SolarSystem, places[1].Kind);
    }
}
