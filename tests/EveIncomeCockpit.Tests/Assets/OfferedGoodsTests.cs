using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class OfferedGoodsTests
{
    private const int Mineral = 34;
    private const int Blueprint = 900;
    private const int Unpriced = 901;

    // Cancelling a listing of a blueprint or an unpriced item adds nothing to secured wealth, so neither counts here.
    [Fact]
    public void Offered_goods_count_at_market_value_without_blueprints_and_unpriced_items()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var prices = new PriceBook([new JitaQuote(Mineral, 5m, 7m, now), new JitaQuote(Blueprint, 1_000m, 1_000m, now)], new Dictionary<int, decimal>());

        var value = OfferedGoods.MarketValue([(Mineral, 10), (Blueprint, 1), (Unpriced, 4)], prices, TypeOf);

        Assert.Equal(60m, value);
    }

    private static ItemType? TypeOf(int typeId)
    {
        return typeId == Blueprint ? new ItemType(Blueprint, 1, 9, null, "Blueprint", "Blueprint") : null;
    }
}
