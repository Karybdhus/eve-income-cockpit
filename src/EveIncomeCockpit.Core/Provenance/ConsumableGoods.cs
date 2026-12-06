using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Item types that are used up in play without any record: acceleration gate keys such as the Criterion Cipher, and
/// filaments. Bought units that vanish from the account are the cost of the activity they were used for, ratting
/// sites and abyssal runs. Other types are not watched: moving, fitting, couriering and losses change them too often
/// to tell use from movement.
/// </summary>
public static class ConsumableGoods
{
    private const int GroupAccelerationGateKeys = 474;
    private const int GroupAbyssalFilaments = 1979;
    private const int GroupFilaments = 4041;

    private static readonly HashSet<int> Groups = [GroupAccelerationGateKeys, GroupAbyssalFilaments, GroupFilaments];

    /// <summary>The income category a used-up unit costs, or null when the type is not watched.</summary>
    public static IncomeCategory? CostCategoryOf(ItemType? type)
    {
        return type is not null && Groups.Contains(type.GroupId) ? IncomeCategory.Ratting : null;
    }
}
