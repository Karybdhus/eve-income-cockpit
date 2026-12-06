namespace EveIncomeCockpit.Core.Corporation;

/// <summary>
/// Which in-game roles open the corporation's finances. Only Director, Accountant and Junior Accountant read wallets;
/// only a Director reads the division names. Every other role, division take roles included, sees nothing.
/// </summary>
public static class CorporationRoles
{
    public const string Director = "Director";

    private static readonly HashSet<string> FinanceRoles = [Director, "Accountant", "Junior_Accountant"];

    public static bool OpensFinances(IReadOnlyCollection<string> roles)
    {
        ArgumentNullException.ThrowIfNull(roles);

        return roles.Any(FinanceRoles.Contains);
    }

    public static bool IsDirector(IReadOnlyCollection<string> roles)
    {
        ArgumentNullException.ThrowIfNull(roles);

        return roles.Contains(Director);
    }

    /// <summary>NPC corporations (ids below 2,000,000) have no player finances.</summary>
    public static bool IsPlayerCorporation(long corporationId)
    {
        return corporationId >= 2_000_000;
    }
}
