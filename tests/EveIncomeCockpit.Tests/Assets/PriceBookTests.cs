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

        Assert.Equal(new UnitPrice(34, 5.5m, PriceSource.JitaMidpoint), book.Find(34));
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

        Assert.Equal(new UnitPrice(1, 135.8m, PriceSource.JitaOneSide), book.Find(1));
        Assert.Equal(new UnitPrice(2, 7m, PriceSource.CcpAverage), book.Find(2));
        Assert.Equal(new UnitPrice(3, 9m, PriceSource.CcpAverage), book.Find(3));
    }
}
