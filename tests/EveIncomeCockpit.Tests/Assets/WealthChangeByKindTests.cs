using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class WealthChangeByKindTests
{
    // Listing goods moves value from modules to sell orders; the total only gains the wallet's 50 and the higher price.
    [Fact]
    public void Every_kind_and_the_sell_orders_add_up_to_the_total()
    {
        var change = WealthChangeByKind.Of([Snapshot(0, 100m, 900m, 0m)], [], [Snapshot(5, 150m, 600m, 330m)]);

        Assert.NotNull(change);
        Assert.Equal(50m, change.Kinds[WealthCategory.Wallet]);
        Assert.Equal(-300m, change.Kinds[WealthCategory.Modules]);
        Assert.Equal(330m, change.SellOrders);
        Assert.Equal(80m, change.Total);
    }

    [Fact]
    public void An_unmeasured_part_at_either_end_makes_the_change_unknown()
    {
        Assert.Null(WealthChangeByKind.Of([Snapshot(0, 100m, 900m, null)], [], [Snapshot(5, 150m, 600m, 330m)]));
        Assert.Null(WealthChangeByKind.Of([Snapshot(0, 100m, 900m, 0m)], [], [Snapshot(5, 150m, 600m, null)]));
    }

    private static WealthSnapshot Snapshot(int hours, decimal wallet, decimal modules, decimal? sellPending)
    {
        var assets = new AssetValue(modules, 0m, new Dictionary<WealthCategory, decimal> { [WealthCategory.Modules] = modules }, 1, 0, 0);

        return new WealthSnapshot("a", AssetSamples.At.AddHours(hours), wallet, assets, 0m, sellPending);
    }
}
