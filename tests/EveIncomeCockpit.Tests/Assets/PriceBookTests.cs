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
            new(35, null, 6m, AssetSamples.At),
        ];
        var averages = new Dictionary<int, decimal> { [34] = 100m, [35] = 7m, [36] = 0m };

        var book = new PriceBook(jita, averages);

        Assert.Equal(new UnitPrice(34, 5.5m, PriceSource.JitaMidpoint), book.Find(34));
        Assert.Equal(new UnitPrice(35, 7m, PriceSource.CcpAverage), book.Find(35));
        Assert.Null(book.Find(36));
        Assert.Null(book.Find(37));
    }
}
