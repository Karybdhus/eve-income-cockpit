using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class JitaQuoteTests
{
    [Fact]
    public void Jita_midpoint_uses_best_bid_and_ask_and_keeps_half_cents()
    {
        var quote = new JitaQuote(34, 10.00m, 10.01m, AssetSamples.At);

        Assert.Equal(10.005m, quote.Midpoint);
    }

    [Theory]
    [InlineData(11.0, 10.0)]
    [InlineData(0.0, 10.0)]
    [InlineData(10.0, 0.0)]
    public void Crossed_or_non_positive_sides_have_no_midpoint(double bid, double ask)
    {
        var quote = new JitaQuote(34, (decimal)bid, (decimal)ask, AssetSamples.At);

        Assert.Null(quote.Midpoint);
    }

    [Fact]
    public void A_missing_side_has_no_midpoint()
    {
        Assert.Null(new JitaQuote(34, null, 10m, AssetSamples.At).Midpoint);
        Assert.Null(new JitaQuote(34, 10m, null, AssetSamples.At).Midpoint);
    }

    [Fact]
    public void Quote_from_region_orders_uses_only_the_jita_station()
    {
        RegionOrder[] orders =
        [
            new(1, 34, EveIds.StationJita44, true, 9.50m),
            new(2, 34, EveIds.StationJita44, true, 9.80m),
            new(3, 34, EveIds.StationJita44, false, 10.20m),
            new(4, 34, EveIds.StationJita44, false, 10.10m),
            new(5, 34, 60008494, true, 12.00m),
            new(6, 34, 60008494, false, 8.00m),
        ];

        var quote = JitaQuote.FromOrders(34, orders, EveIds.StationJita44, AssetSamples.At);

        Assert.Equal(9.80m, quote.BestBid);
        Assert.Equal(10.10m, quote.BestAsk);
        Assert.Equal(9.95m, quote.Midpoint);
    }

    [Fact]
    public void Quote_without_station_orders_has_no_sides()
    {
        var quote = JitaQuote.FromOrders(34, [new RegionOrder(1, 34, 60008494, false, 5m)], EveIds.StationJita44, AssetSamples.At);

        Assert.Null(quote.BestBid);
        Assert.Null(quote.BestAsk);
    }
}
