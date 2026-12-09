using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class PriceBookTests
{
    [Fact]
    public void Missing_jita_prices_use_positive_ccp_averages_only_and_jita_keeps_priority()
    {
        JitaQuote[] jita =
        [
            new(34, 5m, 6m, AssetSamples.At),
            new(35, 7m, 6m, AssetSamples.At),
        ];
        var averages = new Dictionary<int, decimal> { [34] = 100m, [35] = 7m, [36] = 0m };

        var book = new PriceBook(jita, averages);

        Assert.Equal(new UnitPrice(34, 5.5m, PriceSource.JitaMidpoint, IsDoubtful: true), book.Find(34));
        Assert.Equal(new UnitPrice(35, 7m, PriceSource.CcpAverage), book.Find(35));
        Assert.Null(book.Find(36));
        Assert.Null(book.Find(37));
    }

    // A lone order can be far off (45 M bid on a 2.2 bn capital), so it only prices types CCP has no average for.
    [Fact]
    public void A_one_sided_jita_book_prices_only_types_without_a_ccp_average()
    {
        JitaQuote[] jita =
        [
            new(1, 135.8m, null, AssetSamples.At),
            new(2, null, 6m, AssetSamples.At),
            new(3, 0m, null, AssetSamples.At),
        ];
        var averages = new Dictionary<int, decimal> { [2] = 7m, [3] = 9m };

        var book = new PriceBook(jita, averages);

        Assert.Equal(new UnitPrice(1, 135.8m, PriceSource.JitaOneSide, IsDoubtful: true), book.Find(1));
        Assert.Equal(new UnitPrice(2, 7m, PriceSource.CcpAverage), book.Find(2));
        Assert.Equal(new UnitPrice(3, 9m, PriceSource.CcpAverage), book.Find(3));
    }

    // The midpoint stays the price (Jita is the market); the flag only tells the user to check it.
    [Fact]
    public void A_midpoint_far_from_the_ccp_average_is_used_but_flagged()
    {
        JitaQuote[] jita =
        [
            new(1, 100m, 120m, AssetSamples.At),
            new(2, 100m, 120m, AssetSamples.At),
            new(3, 100m, 120m, AssetSamples.At),
            new(4, 100m, 120m, AssetSamples.At),
        ];
        var averages = new Dictionary<int, decimal> { [1] = 30m, [2] = 400m, [3] = 330m };

        var book = new PriceBook(jita, averages);

        Assert.Equal(new UnitPrice(1, 110m, PriceSource.JitaMidpoint, IsDoubtful: true), book.Find(1));
        Assert.Equal(new UnitPrice(2, 110m, PriceSource.JitaMidpoint, IsDoubtful: true), book.Find(2));
        Assert.Equal(new UnitPrice(3, 110m, PriceSource.JitaMidpoint), book.Find(3));
        Assert.Equal(new UnitPrice(4, 110m, PriceSource.JitaMidpoint), book.Find(4));
    }

    // Trades in or near a wide gap put the average there: the market is genuine, not a stale order.
    [Fact]
    public void A_wide_gap_with_the_ccp_average_inside_the_book_is_not_flagged()
    {
        JitaQuote[] jita =
        [
            new(1, 6_000m, 168_000m, AssetSamples.At),
            new(2, 9_500m, 60_000m, AssetSamples.At),
        ];
        var averages = new Dictionary<int, decimal> { [1] = 11_500m, [2] = 9_400m };

        var book = new PriceBook(jita, averages);

        Assert.Equal(new UnitPrice(1, 87_000m, PriceSource.JitaMidpoint), book.Find(1));
        Assert.Equal(new UnitPrice(2, 34_750m, PriceSource.JitaMidpoint), book.Find(2));
    }
}
