using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Trading;

public sealed class TradeResultTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_tax_is_the_next_entry_of_the_same_character_in_the_same_second()
    {
        var links = SalesTaxLinks.Link(
        [
            Entry("market_transaction", 100m, id: 10),
            Entry("transaction_tax", -4m, id: 11),
            Entry("market_transaction", 50m, id: 20),
            Entry("transaction_tax", -2m, id: 22),
        ]);

        Assert.Equal(-4m, links[(1, 10)].Amount);
        Assert.False(links.ContainsKey((1, 20)));
    }

    [Fact]
    public void A_bought_item_earns_revenue_minus_sales_tax_and_cost()
    {
        var result = new TradeResult(Sale(10, 12m), Cover(new LotUse("b", LotOrigin.MarketPurchase, 10, 10m)), -4m);

        Assert.Equal(SaleKind.Trade, result.Kind);
        Assert.Equal(120m - 4m - 100m, result.Profit);
    }

    [Fact]
    public void Without_a_linked_tax_or_a_cost_basis_the_profit_stays_unknown()
    {
        Assert.Null(new TradeResult(Sale(10, 12m), Cover(new LotUse("b", LotOrigin.MarketPurchase, 10, 10m)), null).Profit);
        Assert.Null(new TradeResult(Sale(10, 12m), new DisposalCover(Disposal(10), [], 10), -4m).Profit);
        Assert.Equal(SaleKind.UnknownBasis, new TradeResult(Sale(10, 12m), Cover(new LotUse("c", LotOrigin.ContractPurchase, 10, null)), -4m).Kind);
    }

    [Fact]
    public void Opening_stock_earns_its_real_sale_price_not_the_difference_to_an_estimate()
    {
        var result = new TradeResult(Sale(1, 450m), Cover(new LotUse("o", LotOrigin.OpeningStock, 1, 500m)), -20m);

        Assert.Equal(SaleKind.OpeningStock, result.Kind);
        Assert.Equal(430m, result.Profit);
    }

    [Fact]
    public void A_drop_costs_nothing_so_the_price_minus_sales_tax_is_profit()
    {
        var result = new TradeResult(Sale(1, 400m), Cover(new LotUse("d", LotOrigin.Drop, 1, 0m)), -20m);

        Assert.Equal(SaleKind.Drop, result.Kind);
        Assert.Equal(380m, result.Profit);
    }

    private static WalletTransaction Sale(int quantity, decimal unitPrice)
    {
        return new WalletTransaction(1, 1, At, 34, quantity, unitPrice, 900, 60003760, IsBuy: false, IsPersonal: true, 10);
    }

    private static Disposal Disposal(long quantity)
    {
        return new Disposal("tx:1", 34, quantity, At);
    }

    private static DisposalCover Cover(LotUse use)
    {
        return new DisposalCover(Disposal(use.Quantity), [use], 0);
    }
}
