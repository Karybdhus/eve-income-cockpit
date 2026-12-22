using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Tests.Trading;

/// <summary>
/// Buy orders placed at one market that also fill at a station of another system, as with a range of several jumps.
/// </summary>
public sealed class BuyOrderFillsTests
{
    private const long OrderMarket = 1_000_000_000_001;
    private const long OtherStation = 60000002;
    private static readonly DateTimeOffset Placed = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_purchase_at_another_station_belongs_to_the_buy_order_and_carries_its_listing_fee()
    {
        PlacedOrder[] orders = [Order(1, Placed, 100m, 100)];
        WalletTransaction[] purchases = [Purchase(11, Placed.AddHours(1), 100m, 40, OtherStation)];
        JournalEntry[] journal = [Entry(1, Placed, "brokers_fee", -100m), Entry(2, Placed, "market_provider_tax", -5m)];

        var split = ListingFees.Split(journal, orders, OrderFills.Match(orders, purchases), purchases);

        Assert.Equal(-42m, split.ByTransaction[(1, 11)]);
        Assert.Equal([new BrokerFee(Placed, -63m)], split.Running);
        Assert.Equal([new OrderFee(1, Placed, OrderFeeKind.NewBuyOrder, orders[0], -105m, -42m)], split.Fees);
    }

    [Fact]
    public void An_instant_purchase_at_the_price_of_a_buy_order_does_not_belong_to_it()
    {
        PlacedOrder[] orders = [Order(1, Placed, 10m, 100)];
        WalletTransaction[] purchases = [Purchase(11, Placed.AddHours(1), 10m, 40, OrderMarket), Purchase(12, Placed.AddHours(2), 10m, 5, OtherStation)];
        var instant = InstantPurchases.Of([Entry(5, Placed.AddHours(1), "market_escrow", -400m, contextId: 11)]);

        var fills = OrderFills.Match(orders, purchases, instant);

        Assert.Equal([(1L, 12L)], fills.Keys);
    }

    [Fact]
    public void Only_the_price_the_order_had_at_the_moment_of_the_purchase_counts()
    {
        PlacedOrder[] orders = [Order(1, Placed, 10m, 100), Order(1, Placed.AddHours(2), 12m, 100)];

        var fills = OrderFills.Match(orders,
            [Purchase(11, Placed.AddHours(1), 10m, 5, OtherStation), Purchase(12, Placed.AddHours(3), 10m, 5, OtherStation), Purchase(13, Placed.AddHours(3), 12m, 5, OtherStation)]);

        Assert.Equal(10m, fills[(1, 11)].Price);
        Assert.Equal(12m, fills[(1, 13)].Price);
        Assert.False(fills.ContainsKey((1, 12)));
    }

    [Fact]
    public void Of_orders_at_one_price_the_one_with_enough_open_units_wins_then_the_same_station_then_the_older_one()
    {
        PlacedOrder[] orders = [Order(1, Placed, 10m, 30), Order(2, Placed.AddMinutes(1), 10m, 100), Order(3, Placed.AddMinutes(2), 10m, 100, OtherStation)];

        var fills = OrderFills.Match(orders,
        [
            Purchase(11, Placed.AddHours(1), 10m, 20, 60000003),
            Purchase(12, Placed.AddHours(2), 10m, 20, 60000003),
            Purchase(13, Placed.AddHours(3), 10m, 5, OtherStation),
        ]);

        Assert.Equal((1L, 2L, 3L), (fills[(1, 11)].OrderId, fills[(1, 12)].OrderId, fills[(1, 13)].OrderId));
    }

    [Fact]
    public void A_filled_order_takes_no_more_purchases()
    {
        var fills = OrderFills.Match([Order(1, Placed, 10m, 30)],
            [Purchase(11, Placed.AddHours(1), 10m, 30, OtherStation), Purchase(12, Placed.AddHours(2), 10m, 1, OtherStation)]);

        Assert.Equal([(1L, 11L)], fills.Keys);
    }

    private static PlacedOrder Order(long orderId, DateTimeOffset issued, decimal price, long volume, long location = OrderMarket)
    {
        return new PlacedOrder(1, orderId, issued, 34, location, true, price, volume);
    }

    private static WalletTransaction Purchase(long id, DateTimeOffset at, decimal price, int quantity, long location)
    {
        return new WalletTransaction(id, 1, at, 34, quantity, price, 900, location, IsBuy: true, IsPersonal: true, 100 + id);
    }

    private static JournalEntry Entry(long id, DateTimeOffset at, string refType, decimal amount, long? contextId = null)
    {
        return new JournalEntry(id, 1, at, refType, amount, null, null, null, contextId, contextId is null ? null : "market_transaction_id", "synthetic", null, null, null);
    }
}
