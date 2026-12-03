using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Which item types the app watches for drops: rare modules (faction, officer, deadspace, abyssal) and
/// implants. Common items are not tracked, because mining, industry and moving stock change them all the time.
/// </summary>
public static class DropTracking
{
    public static bool IsTracked(ItemType? type)
    {
        if (type is null)
        {
            return false;
        }

        return PrimePieces.IsRareModule(type) || (type.CategoryId == EveIds.CategoryImplant && type.GroupId != EveIds.GroupBooster);
    }
}
