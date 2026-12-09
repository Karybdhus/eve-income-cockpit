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

    // The active Jita side beats the CCP average; a book without a positive order falls back to the average.
    [Fact]
    public void A_one_sided_jita_book_prices_its_type_before_the_ccp_average()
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
        Assert.Equal(new UnitPrice(2, 6m, PriceSource.JitaOneSide), book.Find(2));
        Assert.Equal(new UnitPrice(3, 9m, PriceSource.CcpAverage), book.Find(3));
    }

    // A capital cannot enter highsec, so its lone Jita buy order is no price.
    [Fact]
    public void Types_not_sold_in_jita_ignore_their_jita_orders()
    {
        JitaQuote[] jita =
        [
            new(23757, 45_000_000m, null, AssetSamples.At),
            new(23758, 40_000_000m, null, AssetSamples.At),
        ];
        var averages = new Dictionary<int, decimal> { [23757] = 2_250_000_000m };

        var book = new PriceBook(jita, averages, new HashSet<int> { 23757, 23758 });

        Assert.Equal(new UnitPrice(23757, 2_250_000_000m, PriceSource.CcpAverage), book.Find(23757));
        Assert.Null(book.Find(23758));
    }
}
