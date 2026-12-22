using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Tests.Provenance;

public sealed class EventGoodsTests
{
    [Theory]
    [InlineData(1950, 91)]
    [InlineData(4726, 2118)]
    [InlineData(1088, 30)]
    [InlineData(1194, 63)]
    [InlineData(4972, 17)]
    [InlineData(4041, 17)]
    [InlineData(500, 8)]
    public void Skins_paints_apparel_special_editions_event_tech_filaments_and_festival_charges_are_event_goods(int groupId, int categoryId)
    {
        Assert.True(EventGoods.Is(new ItemType(1, groupId, categoryId, null, "Event item", "Event-Gegenstand")));
    }

    [Fact]
    public void Common_modules_and_minerals_are_no_event_goods()
    {
        Assert.False(EventGoods.Is(new ItemType(2, 72, EveIds.CategoryModule, 4, "Smartbomb", "Smartbomb")));
        Assert.False(EventGoods.Is(new ItemType(34, 18, EveIds.CategoryMaterial, null, "Tritanium", "Tritanium")));
        Assert.False(EventGoods.Is(null));
    }
}
