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
        Assert.Null(result.Covers.Single().ProfitCost);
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

    private static Acquisition Buy(string id, long quantity, decimal unitCost, DateTimeOffset at)
    {
        return new Acquisition(id, 34, quantity, unitCost, at, LotOrigin.MarketPurchase);
    }
}
