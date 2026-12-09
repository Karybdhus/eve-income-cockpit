using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Mining;

namespace EveIncomeCockpit.Tests.Mining;

public sealed class CompressedOreTests
{
    [Fact]
    public void Ore_ice_and_gas_pair_with_their_compressed_form_by_name_and_other_types_do_not()
    {
        ItemType[] types =
        [
            new(10, 4759, EveIds.CategoryAsteroid, null, "Ore A", "Erz A"),
            new(11, 4759, EveIds.CategoryAsteroid, null, "Compressed Ore A", "Komprimiertes Erz A"),
            new(20, 711, 2, null, "Gas B", "Gas B"),
            new(21, 4168, 2, null, "Compressed Gas B", "Komprimiertes Gas B"),
            new(30, 4759, EveIds.CategoryAsteroid, null, "Ore C", "Erz C"),
            new(40, 1, 7, null, "Module D", "Modul D"),
            new(41, 1, 7, null, "Compressed Module D", "Modul D komprimiert"),
        ];

        var pairs = CompressedOre.Pairs(types);

        Assert.Equal(new Dictionary<int, int> { [10] = 11, [20] = 21 }, pairs);
    }
}
