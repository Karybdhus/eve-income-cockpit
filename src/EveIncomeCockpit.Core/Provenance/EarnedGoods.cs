using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Item kinds sold before the first scan that still count as gained by playing: salvage, hacking finds, ore, ice, gas
/// and planetary goods. Loot (modules, charges, commodities, event items) does not: the keys and filaments that opened
/// those sites were used up before tracking and cannot be told apart, so that loot stays opening stock like its keys
/// (user, 2026-12-09). Ships, blueprints, unknown types and everything else count as owned.
/// </summary>
public static class EarnedGoods
{
    public static bool IsEarned(ItemType? type)
    {
        if (type is null || type.CategoryId == EveIds.CategoryShip)
        {
            return false;
        }

        return ContractIncomeCategories.Of(type) is { } category && category is not (IncomeCategory.Misc or IncomeCategory.Loot);
    }
}
