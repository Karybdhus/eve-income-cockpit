using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Tests.Assets;

namespace EveIncomeCockpit.Tests.Provenance;

public sealed class EarnedGoodsTests
{
    private const int CategoryCommodity = 17;
    private const int CategorySpecialEditionAssets = 63;

    [Theory]
    [InlineData(CategoryCommodity, false)]
    [InlineData(CategorySpecialEditionAssets, false)]
    [InlineData(EveIds.CategoryModule, false)]
    [InlineData(EveIds.CategoryAsteroid, true)]
    [InlineData(EveIds.CategoryShip, false)]
    [InlineData(EveIds.CategoryBlueprint, false)]
    [InlineData(EveIds.CategoryMaterial, false)]
    public void Gathered_goods_are_earned_loot_ships_blueprints_and_the_rest_are_not(int categoryId, bool earned)
    {
        Assert.Equal(earned, EarnedGoods.IsEarned(AssetSamples.Type(1, categoryId, groupId: 1)));
    }

    [Fact]
    public void An_unknown_type_is_not_earned()
    {
        Assert.False(EarnedGoods.IsEarned(null));
    }

    // Earned goods sold beyond what was bought before the scan were gained then; bought goods and other kinds keep their balance.
    [Fact]
    public void Only_earned_goods_sold_beyond_purchases_leave_the_net_purchases()
    {
        var net = new Dictionary<int, long> { [1] = -50, [2] = -3, [3] = 7 };

        var result = OpeningStock.WithoutEarnedSales(net, typeId => typeId != 2);

        Assert.Equal(0, result[1]);
        Assert.Equal(-3, result[2]);
        Assert.Equal(7, result[3]);
    }
}
