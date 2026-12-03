using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Tests.Trading;

public sealed class OrderFillsTests
{
    private const long Station = 60003760;
    private static readonly DateTimeOffset Placed = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_fill_at_the_order_price_after_it_was_placed_belongs_to_the_order()
    {
        var placed = OrderFills.PlacedAt([Order(1, Placed, 10m)], [Sale(1, Placed.AddHours(1), 10m)]);

        Assert.Equal(Placed, placed[(1, 1)]);
    }

    [Fact]
    public void A_sale_at_another_price_or_before_the_order_belongs_to_no_order()
    {
        var placed = OrderFills.PlacedAt([Order(1, Placed, 10m)], [Sale(1, Placed.AddHours(1), 9m), Sale(2, Placed.AddHours(-1), 10m)]);

        Assert.Empty(placed);
    }

    [Fact]
    public void After_a_price_change_the_order_still_counts_as_placed_at_its_first_version()
    {
        var changed = Placed.AddHours(3);
        var placed = OrderFills.PlacedAt([Order(1, Placed, 10m), Order(1, changed, 9m)], [Sale(2, changed.AddHours(1), 9m)]);

        Assert.Equal(Placed, placed[(1, 2)]);
    }

    [Fact]
    public void Broker_fees_and_scc_surcharges_are_running_costs_on_their_own_day()
    {
        var fees = BrokerFee.From(
        [
            Entry(1, "brokers_fee", -20m),
            Entry(2, "market_provider_tax", -5m),
            Entry(3, "transaction_tax", -4m),
            Entry(4, "brokers_fee", 3m),
        ]);

        Assert.Equal([new BrokerFee(Placed, -20m), new BrokerFee(Placed, -5m)], fees);
    }

    private static PlacedOrder Order(long orderId, DateTimeOffset issued, decimal price)
    {
        return new PlacedOrder(1, orderId, issued, 34, Station, false, price, 100);
    }

    private static JournalEntry Entry(long id, string refType, decimal amount)
    {
        return new JournalEntry(id, 1, Placed, refType, amount, null, null, null, null, null, "fee", null, null, null);
    }

    private static WalletTransaction Sale(long id, DateTimeOffset at, decimal price)
    {
        return new WalletTransaction(id, 1, at, 34, 10, price, 900, Station, IsBuy: false, IsPersonal: true, id);
    }
}
