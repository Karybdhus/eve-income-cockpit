using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class WealthTests
{
    private static readonly AssetValue Assets = new(
        1000m,
        0m,
        new Dictionary<WealthCategory, decimal> { [WealthCategory.Ships] = 800m, [WealthCategory.Modules] = 200m },
        2,
        0,
        0);

    [Fact]
    public void Buy_escrow_is_secured_and_sell_orders_are_pending_at_their_own_price()
    {
        MarketOrder[] orders =
        [
            Order(1, isBuy: true, price: 10m, remain: 5, escrow: 50m),
            Order(2, isBuy: false, price: 10.005m, remain: 3, escrow: null),
        ];

        var totals = OrderTotals.Of(orders);

        Assert.Equal(50m, totals.BuyEscrow);
        Assert.Equal(30.02m, totals.SellPending);
    }

    [Fact]
    public void Missing_escrow_on_a_buy_order_makes_escrow_unknown_not_zero()
    {
        var totals = OrderTotals.Of([Order(1, isBuy: true, price: 10m, remain: 5, escrow: null)]);

        Assert.Null(totals.BuyEscrow);
    }

    [Fact]
    public void Secured_wealth_is_wallet_assets_and_escrow_and_pending_stays_apart()
    {
        var snapshot = new WealthSnapshot("1", AssetSamples.At, 500m, Assets, 50m, 30m);

        Assert.Equal(1550m, snapshot.Secured);
        Assert.Empty(snapshot.MissingParts);
        Assert.Equal(1550m, snapshot.Slices().Values.Sum());
    }

    [Fact]
    public void A_missing_part_makes_secured_wealth_unknown_and_names_the_part()
    {
        var snapshot = new WealthSnapshot("1", AssetSamples.At, null, Assets, 50m, null);

        Assert.Null(snapshot.Secured);
        Assert.Equal([WealthPart.Wallet, WealthPart.SellOrders], snapshot.MissingParts);
        Assert.False(snapshot.Slices().ContainsKey(WealthCategory.Wallet));
    }

    [Fact]
    public void Combined_wealth_is_unknown_if_one_character_is_incomplete_but_shows_the_known_part()
    {
        WealthSnapshot[] snapshots =
        [
            new("1", AssetSamples.At, 500m, Assets, 0m, 30m),
            new("2", AssetSamples.At, 100m, null, 0m, 0m),
        ];

        var total = WealthTotal.Combine(snapshots);

        Assert.Null(total.Secured);
        Assert.Equal(1600m, total.KnownSecured);
        Assert.Equal(30m, total.Pending);
        Assert.Equal(["2"], total.IncompleteCharacters);
    }

    // Blueprints never have a market price; counting them as unpriced stacks hid the few items that really lack one.
    [Fact]
    public void Unpriced_stacks_and_blueprints_are_counted_apart()
    {
        WealthSnapshot[] snapshots =
        [
            new("1", AssetSamples.At, 0m, Assets with { UnpricedStacks = 2, Blueprints = 30 }, 0m, 0m),
            new("2", AssetSamples.At, 0m, Assets with { UnpricedStacks = 1, Blueprints = 5 }, 0m, 0m),
        ];

        var total = WealthTotal.Combine(snapshots);

        Assert.Equal((3, 35), (total.UnpricedStacks, total.Blueprints));
    }

    [Fact]
    public void No_snapshot_means_unknown_not_zero()
    {
        var total = WealthTotal.Combine([]);

        Assert.Null(total.Secured);
        Assert.Null(total.Pending);
    }

    private static MarketOrder Order(long id, bool isBuy, decimal price, long remain, decimal? escrow)
    {
        return new MarketOrder(id, 34, EveIds.StationJita44, isBuy, price, remain, remain, escrow, AssetSamples.At);
    }
}
