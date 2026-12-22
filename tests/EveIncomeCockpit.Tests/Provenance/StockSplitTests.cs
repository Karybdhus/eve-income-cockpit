using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Tests.Provenance;

public sealed class StockSplitTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Planetary_goods_beyond_every_lot_are_own_production()
    {
        var split = StockSplit.Of([Lot(LotOrigin.OpeningStock, 100)], 1_000, isPlanetary: true);

        Assert.Equal(100, split.Opening);
        Assert.Equal(900, split.Produced);
        Assert.Equal(0, split.Unexplained);
        Assert.Equal(1_000, split.Quantity);
    }

    [Fact]
    public void Other_goods_beyond_every_lot_stay_unexplained()
    {
        var split = StockSplit.Of([Lot(LotOrigin.MarketPurchase, 10)], 12, isPlanetary: false);

        Assert.Equal(10, split.Bought);
        Assert.Equal(0, split.Produced);
        Assert.Equal(2, split.Unexplained);
    }

    // Boosters and event items a ratter holds were found, not bought; only a trader's stock can miss a purchase.
    [Fact]
    public void Goods_beyond_every_lot_held_outside_trading_count_as_dropped()
    {
        var split = StockSplit.Of([Lot(LotOrigin.OpeningStock, 2)], 10, isPlanetary: false, heldOutsideTrading: 6);

        Assert.Equal(2, split.Opening);
        Assert.Equal(6, split.Dropped);
        Assert.Equal(2, split.Unexplained);
        Assert.Equal(10, split.Quantity);
    }

    // Industry output and mined ore are lots of their own; they count in the quantity instead of vanishing from it.
    [Fact]
    public void Industry_and_mining_lots_count_as_own_production()
    {
        var split = StockSplit.Of([Lot(LotOrigin.Industry, 3), Lot(LotOrigin.Mining, 50), Lot(LotOrigin.Drop, 1)], 54, isPlanetary: false);

        Assert.Equal(53, split.Produced);
        Assert.Equal(1, split.Dropped);
        Assert.Equal(54, split.Quantity);
    }

    private static Acquisition Lot(LotOrigin origin, long quantity)
    {
        return new Acquisition($"{origin}:{quantity}", 2393, quantity, 0m, Day, origin);
    }
}
