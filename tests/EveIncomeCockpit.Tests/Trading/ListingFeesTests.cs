using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Tests.Trading;

/// <summary>
/// One character at one station. Order 1 is listed for 100 × 10 with 15 broker fee and 5 SCC (2 %), 80 units sell.
/// Order 2 is only known after a price change (0.4 %, a change fee). Orders 3 and 4 were listed in one second
/// for 1000 and 3000 with one fee of 80. Order 5 is a buy order. One more fee has no order.
/// </summary>
public sealed class ListingFeesTests
{
    private const long Station = 60003760;
    private static readonly DateTimeOffset Start = new(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly ListingFeeSplit _split;

    public ListingFeesTests()
    {
        PlacedOrder[] orders =
        [
            Order(1, Start, false, 10m, 100),
            Order(2, Start.AddHours(1), false, 10m, 100),
            Order(3, Start.AddHours(3), false, 10m, 100),
            Order(4, Start.AddHours(3), false, 30m, 100),
            Order(5, Start.AddHours(4), true, 5m, 100),
        ];
        JournalEntry[] journal =
        [
            Fee(1, Start, "brokers_fee", -15m),
            Fee(2, Start, "market_provider_tax", -5m),
            Fee(3, Start.AddHours(1), "brokers_fee", -4m),
            Fee(4, Start.AddHours(2), "brokers_fee", -7m),
            Fee(5, Start.AddHours(3), "brokers_fee", -80m),
            Fee(6, Start.AddHours(4), "brokers_fee", -10m),
            Fee(7, Start.AddHours(4), "transaction_tax", -3m),
        ];
        WalletTransaction[] transactions =
        [
            Trade(11, Start.AddMinutes(10), false, 10m, 30),
            Trade(12, Start.AddMinutes(20), false, 10m, 50),
            Trade(13, Start.AddHours(1.5), false, 10m, 100),
            Trade(14, Start.AddHours(3.5), false, 10m, 100),
            Trade(15, Start.AddHours(4.5), true, 5m, 50),
        ];

        // Order 2 shares the price of order 1; the later version wins for fills after it.
        var fills = OrderFills.Match(orders, transactions);
        _split = ListingFees.Split(journal, orders, fills, transactions);
    }

    [Fact]
    public void Each_sold_unit_carries_its_share_of_the_listing_fee_with_the_scc_surcharge()
    {
        Assert.Equal(-6m, _split.ByTransaction[(1, 11)]);
        Assert.Equal(-10m, _split.ByTransaction[(1, 12)]);
    }

    [Fact]
    public void A_fee_after_a_price_change_belongs_to_no_unit()
    {
        Assert.False(_split.ByTransaction.ContainsKey((1, 13)));
    }

    [Fact]
    public void Orders_listed_in_one_second_split_the_fee_by_order_value()
    {
        Assert.Equal(-20m, _split.ByTransaction[(1, 14)]);
    }

    [Fact]
    public void A_buy_order_listing_fee_goes_to_the_bought_units()
    {
        Assert.Equal(-5m, _split.ByTransaction[(1, 15)]);
    }

    [Fact]
    public void Everything_not_tied_to_a_traded_unit_stays_a_running_fee_on_its_day()
    {
        Assert.Equal(
            [
                new BrokerFee(Start, -4m),
                new BrokerFee(Start.AddHours(1), -4m),
                new BrokerFee(Start.AddHours(2), -7m),
                new BrokerFee(Start.AddHours(3), -60m),
                new BrokerFee(Start.AddHours(4), -5m),
            ],
            _split.Running.OrderBy(fee => fee.At));
    }

    [Fact]
    public void Every_fee_is_named_by_what_it_was_paid_for_and_the_running_parts_match_the_running_fees()
    {
        Assert.Equal(
            [
                (OrderFeeKind.NewSellOrder, 1L, -20m, -4m),
                (OrderFeeKind.PriceChange, 2L, -4m, -4m),
                (OrderFeeKind.Unknown, 0L, -7m, -7m),
                (OrderFeeKind.NewSellOrder, 3L, -20m, 0m),
                (OrderFeeKind.NewSellOrder, 4L, -60m, -60m),
                (OrderFeeKind.NewBuyOrder, 5L, -10m, -5m),
            ],
            _split.Fees.OrderBy(fee => fee.At).ThenBy(fee => fee.Order?.OrderId).Select(fee => (fee.Kind, fee.Order?.OrderId ?? 0L, fee.Paid, fee.Running)));
        Assert.Equal(_split.Running.Sum(fee => fee.Amount), _split.Fees.Sum(fee => fee.Running));
    }

    private static PlacedOrder Order(long orderId, DateTimeOffset issued, bool isBuy, decimal price, long volume)
    {
        return new PlacedOrder(1, orderId, issued, 34, Station, isBuy, price, volume);
    }

    private static JournalEntry Fee(long id, DateTimeOffset at, string refType, decimal amount)
    {
        return new JournalEntry(id, 1, at, refType, amount, null, null, null, null, null, "fee", null, null, null);
    }

    private static WalletTransaction Trade(long id, DateTimeOffset at, bool isBuy, decimal price, int quantity)
    {
        return new WalletTransaction(id, 1, at, 34, quantity, price, 99, Station, isBuy, true, 100 + id);
    }
}
