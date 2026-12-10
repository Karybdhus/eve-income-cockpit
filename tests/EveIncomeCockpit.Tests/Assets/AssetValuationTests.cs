using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class AssetValuationTests
{
    private static readonly Dictionary<int, ItemType> Types = new()
    {
        [34] = AssetSamples.Type(34, EveIds.CategoryMaterial),
        [587] = AssetSamples.Type(587, EveIds.CategoryShip),
        [2048] = AssetSamples.Type(2048, EveIds.CategoryModule),
        [971] = AssetSamples.Type(971, 9),
    };

    // A priced blueprint original still stays out of the wealth: its NPC value lives in the blueprint library.
    [Fact]
    public void Blueprint_originals_are_counted_but_never_valued()
    {
        var prices = AssetSamples.Prices((971, 80_000_000m, 90_000_000m), (34, 5m, 5m));

        var value = AssetValuation.Value([AssetSamples.InStation(1, 971, 1), AssetSamples.InStation(2, 34, 1)], prices, Types.GetValueOrDefault);

        Assert.Equal(5m, value.Total);
        Assert.Equal(1, value.Blueprints);
    }

    [Fact]
    public void Asset_valuation_includes_fitted_and_cargo_quantities_and_marks_unknown_prices_and_copies()
    {
        AssetItem[] items =
        [
            AssetSamples.InStation(1, 587, 1),
            AssetSamples.Inside(2, 2048, 1, "HiSlot0"),
            AssetSamples.Inside(3, 34, 1, "Cargo", 3),
            AssetSamples.InStation(4, 999999, 1),
            AssetSamples.InStation(5, 34, 1, copy: true),
        ];
        var prices = AssetSamples.Prices((587, 1_000_000m, 1_000_000m), (2048, 50m, 50m), (34, 5m, 5.02m));

        var value = AssetValuation.Value(items, prices, Types.GetValueOrDefault);

        Assert.Equal(1_000_065.03m, value.Total);
        Assert.Equal(3, value.PricedStacks);
        Assert.Equal(1, value.UnpricedStacks);
        Assert.Equal(1, value.Blueprints);
        Assert.False(value.IsFullyPriced);
    }

    [Fact]
    public void Half_cents_are_kept_until_the_quantity_is_applied()
    {
        var prices = AssetSamples.Prices((34, 10.00m, 10.01m));

        Assert.Equal(20.01m, AssetValuation.Value([AssetSamples.InStation(1, 34, 2)], prices, Types.GetValueOrDefault).Total);
        Assert.Equal(10.01m, AssetValuation.Value([AssetSamples.InStation(1, 34, 1)], prices, Types.GetValueOrDefault).Total);
    }

    [Fact]
    public void Category_slices_are_cent_exact_shares_of_the_total()
    {
        AssetItem[] items =
        [
            AssetSamples.InStation(1, 34, 1),
            AssetSamples.InStation(2, 2048, 1),
            AssetSamples.InStation(3, 587, 1),
        ];
        var prices = AssetSamples.Prices((34, 1.00m, 1.01m), (2048, 1.00m, 1.01m), (587, 1.00m, 1.01m));

        var value = AssetValuation.Value(items, prices, Types.GetValueOrDefault);

        Assert.Equal(3.02m, value.Total);
        Assert.Equal(value.Total, value.ByCategory.Values.Sum());
        Assert.Equal(1.01m, value.ByCategory[WealthCategory.Ships]);
    }

    [Fact]
    public void Large_summed_values_keep_cents()
    {
        var prices = AssetSamples.Prices((587, 99_999_999_999.99m, 99_999_999_999.99m));
        AssetItem[] items = [AssetSamples.InStation(1, 587, 1), AssetSamples.InStation(2, 587, 1)];

        var value = AssetValuation.Value(items, prices, Types.GetValueOrDefault);

        Assert.Equal(199_999_999_999.98m, value.Total);
    }

    [Fact]
    public void Fallback_share_is_part_of_the_total_not_added_on_top()
    {
        var prices = new PriceBook([new JitaQuote(34, 5m, 5m, AssetSamples.At)], new Dictionary<int, decimal> { [2048] = 7m });
        AssetItem[] items = [AssetSamples.InStation(1, 34, 2), AssetSamples.InStation(2, 2048, 1)];

        var value = AssetValuation.Value(items, prices, Types.GetValueOrDefault);

        Assert.Equal(17m, value.Total);
        Assert.Equal(7m, value.FallbackTotal);
    }

    [Fact]
    public void Container_value_does_not_include_its_contents()
    {
        var types = new Dictionary<int, ItemType> { [3467] = AssetSamples.Type(3467, 2) };
        var prices = AssetSamples.Prices((3467, 1000m, 1000m), (34, 5m, 5m));
        AssetItem[] items = [AssetSamples.InStation(1, 3467, 1), AssetSamples.Inside(2, 34, 1, "Unlocked", 10)];

        var value = AssetValuation.Value(items, prices, types.GetValueOrDefault);

        Assert.Equal(1050m, value.Total);
    }
}
