using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Tests.Provenance;

public sealed class OpeningHolderTests
{
    private const long Pilot = 1;
    private const long Trader = 2;

    private static readonly DateTimeOffset Day = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    // The pilot has three modules fitted since the start; the trader buys three and sells three. The fitted ones stay.
    [Fact]
    public void A_sale_uses_its_own_purchases_before_opening_stock_another_character_holds()
    {
        var fitted = Opening(3) with { Holder = Pilot };
        var bought = new Acquisition("b", 34, 3, 100m, Day.AddDays(7), LotOrigin.MarketPurchase) { Pool = "trading" };
        var sale = new Disposal("s", 34, 3, Day.AddDays(8)) { Pool = "trading", Seller = Trader };

        var result = FifoLedger.Allocate([fitted, bought], [sale]);

        Assert.Equal(3, result.Covers.Single().PurchasedQuantity);
        Assert.Equal(300m, result.Covers.Single().ProfitCost);
        Assert.Equal(Pilot, result.Remaining.Single().Holder);
    }

    [Fact]
    public void A_sale_beyond_its_own_lots_still_uses_opening_stock_another_character_holds()
    {
        var other = Opening(3) with { Holder = Pilot };
        var bought = new Acquisition("b", 34, 1, 100m, Day.AddDays(7), LotOrigin.MarketPurchase) { Pool = "trading" };
        var sale = new Disposal("s", 34, 3, Day.AddDays(8)) { Pool = "trading", Seller = Trader };

        var cover = FifoLedger.Allocate([other, bought], [sale]).Covers.Single();

        Assert.Equal(1, cover.PurchasedQuantity);
        Assert.Equal(2, cover.QuantityFrom(LotOrigin.OpeningStock));
        Assert.Equal(0, cover.Uncovered);
    }

    [Fact]
    public void Own_opening_stock_still_goes_before_newer_purchases()
    {
        var own = Opening(2) with { Holder = Trader };
        var bought = new Acquisition("b", 34, 3, 100m, Day.AddDays(7), LotOrigin.MarketPurchase) { Pool = "trading" };
        var sale = new Disposal("s", 34, 2, Day.AddDays(8)) { Pool = "trading", Seller = Trader };

        var cover = FifoLedger.Allocate([own, bought], [sale]).Covers.Single();

        Assert.Equal(2, cover.QuantityFrom(LotOrigin.OpeningStock));
    }

    [Fact]
    public void The_account_opening_stock_is_split_among_the_characters_that_held_it()
    {
        var shares = new Dictionary<long, IReadOnlyDictionary<int, long>>
        {
            [Pilot] = new Dictionary<int, long> { [34] = 3 },
            [Trader] = new Dictionary<int, long> { [34] = -2 },
            [3] = new Dictionary<int, long> { [34] = 4 },
        };

        var lots = OpeningStock.ByHolder([Opening(5)], shares);

        Assert.Equal([(Pilot, 3L), (3L, 2L)], lots.Select(lot => (lot.Holder!.Value, lot.Quantity)));
        Assert.All(lots, lot => Assert.Equal(LotOrigin.OpeningStock, lot.Origin));
        Assert.Equal(2, lots.Select(lot => lot.SourceId).Distinct().Count());
    }

    [Fact]
    public void Opening_stock_no_character_held_stays_without_a_holder()
    {
        var shares = new Dictionary<long, IReadOnlyDictionary<int, long>> { [Pilot] = new Dictionary<int, long> { [34] = 1 } };

        var lots = OpeningStock.ByHolder([Opening(3)], shares);

        Assert.Equal([(Pilot as long?, 1L), (null, 2L)], lots.Select(lot => (lot.Holder, lot.Quantity)));
    }

    private static Acquisition Opening(long quantity)
    {
        return new Acquisition("opening:account:34", 34, quantity, 90m, Day, LotOrigin.OpeningStock);
    }
}
