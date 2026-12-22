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
            Entry("brokers_fee", -1m, id: 21),
            Entry("transaction_tax", -2m, id: 22),
        ]);

        Assert.Equal(-4m, links[(1, 10)].Amount);
        Assert.False(links.ContainsKey((1, 20)));
    }

    // Journal ids are global: entries of other characters often lie between a sale and its tax (seen in real data).
    [Fact]
    public void Entries_of_other_characters_between_sale_and_tax_do_not_break_the_link()
    {
        var links = SalesTaxLinks.Link(
        [
            Entry("market_transaction", 100m, id: 10),
            Entry("market_transaction", 70m, id: 11, owner: 2),
            Entry("transaction_tax", -3m, id: 12, owner: 2),
            Entry("transaction_tax", -4m, id: 13),
        ]);

        Assert.Equal(-4m, links[(1, 10)].Amount);
        Assert.Equal(-3m, links[(2, 11)].Amount);
    }

    // CCP sometimes books the tax in the following second (seen in real data, 2026-12-12).
    [Fact]
    public void A_tax_booked_one_second_later_is_still_linked_but_not_a_later_or_oversized_one()
    {
        var sale = Entry("market_transaction", 100m, id: 10);
        var nextSecond = Entry("transaction_tax", -4m, id: 12) with { Date = sale.Date.AddSeconds(1) };
        var later = nextSecond with { Date = sale.Date.AddSeconds(2) };
        var oversized = nextSecond with { Amount = -40m };

        Assert.Equal(-4m, SalesTaxLinks.Link([sale, nextSecond])[(1, 10)].Amount);
        Assert.Empty(SalesTaxLinks.Link([sale, later]));
        Assert.Empty(SalesTaxLinks.Link([sale, oversized]));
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
        Assert.Equal(SaleKind.UnknownBasis, new TradeResult(Sale(10, 12m), Cover(new LotUse("c", LotOrigin.ContractPurchase, 10, null)), -4m).Kind);
    }

    // Units no lot covers came in later without a receipt: own production, which cost nothing.
    [Fact]
    public void Uncovered_units_are_own_production_and_not_trading()
    {
        var result = new TradeResult(Sale(10, 12m), new DisposalCover(Disposal(10), [new LotUse("b", LotOrigin.MarketPurchase, 4, 10m)], 6), -4m);

        Assert.Equal(SaleKind.Mixed, result.Kind);
        Assert.Equal(120m - 4m - 40m, result.Profit);
        Assert.Equal(116m * 6 / 10, result.ProductionProceeds);
        Assert.Equal(116m * 4 / 10 - 40m, result.TradeProfit);
        Assert.Equal(SaleKind.OwnProduction, new TradeResult(Sale(10, 12m), new DisposalCover(Disposal(10), [], 10), -4m).Kind);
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

    // A ratter reselling gear it bought: the loss counts, but not as trading (user, 2026-12-22).
    [Fact]
    public void A_resale_outside_trading_is_no_trade_and_keeps_its_gain_or_loss_apart()
    {
        var result = new TradeResult(Sale(1, 95m), Cover(new LotUse("b", LotOrigin.MarketPurchase, 1, 100m)), -5m) { IsResale = true };

        Assert.Equal(SaleKind.Resale, result.Kind);
        Assert.Equal(-10m, result.ResaleProfit);
        Assert.Equal(0m, result.TradeProfit);
        Assert.Equal(0m, result.TradePart(-5m));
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
