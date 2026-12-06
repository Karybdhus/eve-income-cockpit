using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Item kinds a player gains by playing: loot (modules, charges, commodities such as insignias and data, event
/// items), salvage, hacking finds, ore, ice, gas and planetary goods. Ships, blueprints and everything else are
/// what a player buys and keeps, so without a receipt they count as owned, not as earned. An unknown type is not earned.
/// </summary>
public static class EarnedGoods
{
    public static bool IsEarned(ItemType? type)
    {
        if (type is null || type.CategoryId == EveIds.CategoryShip)
        {
            return false;
        }

        return ContractIncomeCategories.Of(type) is { } category && category != IncomeCategory.Misc;
    }
}
