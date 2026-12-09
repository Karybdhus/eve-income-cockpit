namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Ship groups that may not enter high-security space. They cannot be sold in Jita, so a Jita order for them
/// (only ever a lone buy order) says nothing about their value; the CCP average prices them (user, 2026-12-09).
/// </summary>
public static class HighsecBannedShips
{
    private static readonly HashSet<int> Groups =
    [
        30,   // Titan
        485,  // Dreadnought
        547,  // Carrier
        659,  // Supercarrier
        883,  // Capital Industrial Ship
        1538, // Force Auxiliary
        4594, // Lancer Dreadnought
    ];

    public static bool Contains(int groupId)
    {
        return Groups.Contains(groupId);
    }
}
