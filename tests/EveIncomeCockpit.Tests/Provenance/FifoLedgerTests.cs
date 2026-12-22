using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Tests.Provenance;

public sealed class FifoLedgerTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_sale_uses_the_oldest_lots_first_across_characters()
    {
        var result = FifoLedger.Allocate(
            [Buy("a", 10, 5m, Day), Buy("b", 10, 7m, Day.AddHours(1))],
            [new Disposal("s", 34, 15, Day.AddHours(2))]);

        var cover = result.Covers.Single();
        Assert.Equal(10 * 5m + 5 * 7m, cover.ProfitCost);
        Assert.Equal(5, result.Remaining.Single().Quantity);
    }

    [Fact]
    public void A_later_purchase_never_finances_an_earlier_sale()
    {
        var result = FifoLedger.Allocate([Buy("late", 10, 5m, Day.AddDays(1))], [new Disposal("s", 34, 3, Day)]);

        Assert.Equal(3, result.Covers.Single().Uncovered);
        Assert.Equal(0m, result.Covers.Single().ProfitCost);
    }

    [Fact]
    public void Opening_stock_costs_a_sale_nothing_with_or_without_an_estimated_value()
    {
        var valued = new Acquisition("o", 34, 4, 6m, Day, LotOrigin.OpeningStock);
        var unvalued = valued with { UnitCost = null };
        var sale = new Disposal("s", 34, 6, Day.AddHours(2));

        var cover = FifoLedger.Allocate([valued, Buy("b", 10, 5m, Day.AddHours(1))], [sale]).Covers.Single();

        Assert.Equal(4, cover.QuantityFrom(LotOrigin.OpeningStock));
        Assert.Equal(2 * 5m, cover.ProfitCost);
        Assert.Equal(2 * 5m, FifoLedger.Allocate([unvalued, Buy("b", 10, 5m, Day.AddHours(1))], [sale]).Covers.Single().ProfitCost);
    }

    [Fact]
    public void Opening_stock_is_scanned_minus_bought_plus_sold_before_the_scan_never_below_zero()
    {
        var lots = OpeningStock.Lots(
            "1", Day, new Dictionary<int, long> { [34] = 10, [35] = 2, [36] = 0 }, new Dictionary<int, long> { [34] = 4, [35] = 9, [36] = -3 },
            new Dictionary<int, decimal> { [34] = 6m });

        Assert.Equal(6, lots.Single(lot => lot.TypeId == 34).Quantity);
        Assert.Equal(6m, lots.Single(lot => lot.TypeId == 34).UnitCost);
        Assert.Equal(3, lots.Single(lot => lot.TypeId == 36).Quantity);
        Assert.Null(lots.Single(lot => lot.TypeId == 36).UnitCost);
        Assert.DoesNotContain(lots, lot => lot.TypeId == 35);
    }

    // The trader bought 10 ore; the miner sells 8 ore of its own. Opening stock is shared by every character.
    [Fact]
    public void Purchases_cover_only_sales_of_their_pool_while_opening_stock_is_shared()
    {
        var opening = new Acquisition("o", 34, 3, null, Day, LotOrigin.OpeningStock);
        var bought = Buy("b", 10, 5m, Day.AddHours(1)) with { Pool = "trading" };
        var minerSale = new Disposal("m", 34, 8, Day.AddHours(2)) { Pool = "character:2" };

        var cover = FifoLedger.Allocate([opening, bought], [minerSale]).Covers.Single();

        Assert.Equal(3, cover.QuantityFrom(LotOrigin.OpeningStock));
        Assert.Equal(0, cover.PurchasedQuantity);
        Assert.Equal(5, cover.Uncovered);
    }

    // A contract hands 6 bought units from the trader to a ratter, who sells 4 later: they keep their cost.
    [Fact]
    public void A_transfer_between_own_characters_moves_purchased_lots_into_the_receivers_pool()
    {
        var bought = Buy("b", 10, 5m, Day) with { Pool = "trading" };
        var transfer = new LotTransfer("t", 34, 6, Day.AddHours(1), "trading", "character:2");
        var sale = new Disposal("s", 34, 4, Day.AddHours(2)) { Pool = "character:2" };

        var result = FifoLedger.Allocate([bought], [sale], [transfer]);

        Assert.Equal(4 * 5m, result.Covers.Single().ProfitCost);
        Assert.Equal(4, result.Covers.Single().PurchasedQuantity);
        Assert.Equal([2L, 4L], result.Remaining.OrderBy(lot => lot.Pool, StringComparer.Ordinal).Select(lot => lot.Quantity));
    }

    [Fact]
    public void Industry_material_uses_bought_lots_before_older_free_ones_but_a_sale_stays_oldest_first()
    {
        var opening = new Acquisition("o", 34, 10, 0m, Day, LotOrigin.OpeningStock);
        var bought = Buy("b", 10, 5m, Day.AddHours(1));
        var job = new Disposal("job", 34, 12, Day.AddHours(2)) { BoughtFirst = true };
        var sale = new Disposal("s", 34, 4, Day.AddHours(3));

        var result = FifoLedger.Allocate([opening, bought], [job, sale]);

        Assert.Equal([10L, 2L], result.Covers[0].Uses.Select(use => use.Quantity));
        Assert.Equal(10 * 5m, result.Covers[0].ProfitCost);
        Assert.Equal(LotOrigin.OpeningStock, result.Covers[1].Uses.Single().Origin);
        Assert.Equal(4, result.Remaining.Single().Quantity);
    }

    private static Acquisition Buy(string id, long quantity, decimal unitCost, DateTimeOffset at)
    {
        return new Acquisition(id, 34, quantity, unitCost, at, LotOrigin.MarketPurchase);
    }
}
