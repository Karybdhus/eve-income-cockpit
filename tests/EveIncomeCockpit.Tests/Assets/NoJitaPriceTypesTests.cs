using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class NoJitaPriceTypesTests
{
    [Theory]
    [InlineData(547, 6, true)]
    [InlineData(883, 6, true)]
    [InlineData(105, 9, true)]
    [InlineData(513, 6, false)]
    [InlineData(25, 6, false)]
    public void Capitals_banned_from_highsec_and_blueprints_take_no_jita_price(int groupId, int categoryId, bool expected)
    {
        Assert.Equal(expected, NoJitaPriceTypes.Contains(groupId, categoryId));
    }
}
