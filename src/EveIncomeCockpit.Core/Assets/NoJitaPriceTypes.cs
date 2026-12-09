namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Types whose Jita orders say nothing about their value, so the CCP average prices them (user, 2026-12-09):
/// ships that may not enter high-security space cannot be sold in Jita (only lone buy orders exist), and a
/// blueprint original's real value depends on its ME/TE research, which only contracts show.
/// Blueprint copies stay unpriced elsewhere.
/// </summary>
public static class NoJitaPriceTypes
{
    private const int BlueprintCategory = 9;

    private static readonly HashSet<int> HighsecBannedShipGroups =
    [
        30,   // Titan
        485,  // Dreadnought
        547,  // Carrier
        659,  // Supercarrier
        883,  // Capital Industrial Ship
        1538, // Force Auxiliary
        4594, // Lancer Dreadnought
    ];

    public static bool Contains(int groupId, int categoryId)
    {
        return categoryId == BlueprintCategory || HighsecBannedShipGroups.Contains(groupId);
    }
}
