using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Tests.Trading;

public sealed class SalePartsTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    // One bought unit among opening stock showed the loss of that unit for the whole item (user, 2026-12-17).
    [Fact]
    public void A_mixed_sale_splits_into_one_part_per_origin_with_its_share_of_revenue_and_fees()
    {
        var cover = new DisposalCover(new Disposal("s", 34, 4, At), [new LotUse("o", LotOrigin.OpeningStock, 3, 50m), new LotUse("b", LotOrigin.MarketPurchase, 1, 110m)], 0);

        var parts = SaleParts.Of(new TradeResult(Sale(4, 100m), cover, -12m, -4m));

        var opening = parts.Single(part => part.Kind == SaleKind.OpeningStock);
        var bought = parts.Single(part => part.Kind == SaleKind.Trade);
        Assert.Equal((3L, 300m, -12m, 0m, 288m), (opening.Quantity, opening.Revenue, opening.Fees, opening.Cost!.Value, opening.Profit!.Value));
        Assert.Equal((1L, 100m, -4m, 110m, -14m), (bought.Quantity, bought.Revenue, bought.Fees, bought.Cost!.Value, bought.Profit!.Value));
    }

    [Fact]
    public void Units_no_lot_covers_are_own_production_at_no_cost_and_the_parts_add_up_to_the_sale()
    {
        var cover = new DisposalCover(new Disposal("s", 34, 3, At), [new LotUse("m", LotOrigin.Mining, 1, 0m)], 2);

        var part = Assert.Single(SaleParts.Of(new TradeResult(Sale(3, 10m), cover, -1m)));

        Assert.Equal((SaleKind.OwnProduction, 3L, 30m, -1m, 0m), (part.Kind, part.Quantity, part.Revenue, part.Fees, part.Cost!.Value));
    }

    [Fact]
    public void Without_a_cover_or_a_linked_tax_the_profit_stays_unknown()
    {
        Assert.Equal(SaleKind.UnknownBasis, Assert.Single(SaleParts.Of(new TradeResult(Sale(2, 10m), null, -1m))).Kind);

        var cover = new DisposalCover(new Disposal("s", 34, 2, At), [new LotUse("b", LotOrigin.MarketPurchase, 2, 5m)], 0);
        Assert.Null(Assert.Single(SaleParts.Of(new TradeResult(Sale(2, 10m), cover, null))).Profit);

        var unpriced = new DisposalCover(new Disposal("s", 34, 2, At), [new LotUse("c", LotOrigin.ContractPurchase, 2, null)], 0);
        Assert.Null(Assert.Single(SaleParts.Of(new TradeResult(Sale(2, 10m), unpriced, -1m))).Profit);
    }

    private static WalletTransaction Sale(int quantity, decimal unitPrice)
    {
        return new WalletTransaction(1, 1, At, 34, quantity, unitPrice, 2, 3, false, true, 1);
    }
}
