using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Tests.Contracts;

public sealed class ContractIncomeCategoriesTests
{
    private const int CategoryCelestial = 2;
    private const int CategoryAsteroid = 25;

    // Compressed ore and ice keep the groups of their raw ore (asteroid category); gas lives in the celestial category.
    [Theory]
    [InlineData(468, CategoryAsteroid)]
    [InlineData(465, CategoryAsteroid)]
    [InlineData(711, CategoryCelestial)]
    [InlineData(4168, CategoryCelestial)]
    public void Ore_ice_and_gas_raw_or_compressed_count_as_mining(int groupId, int categoryId)
    {
        var type = new ItemType(1, groupId, categoryId, null, "x", "x");

        Assert.Equal(IncomeCategory.Mining, ContractIncomeCategories.Of(type));
    }
}
