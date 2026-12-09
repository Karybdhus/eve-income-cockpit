namespace EveIncomeCockpit.Core.Industry;

/// <summary>The material efficiency rig of a structure profile. A rig only covers some product groups, which the profile's product list narrows down.</summary>
public enum RigTier
{
    None,
    Tech1,
    Tech2,
}

/// <summary>The security band of a solar system, which scales rig bonuses.</summary>
public enum SecurityBand
{
    HighSec,
    LowSec,
    NullSecOrWormhole,
}

/// <summary>
/// The material factor of a job in an Upwell structure: the role bonus of the structure type times the rig bonus,
/// which the security of the system scales. The role bonus is not scaled. Refineries only run reactions, and reaction
/// rigs scale less than manufacturing rigs and do nothing in high security space (SDE attributes 2355 to 2357).
/// </summary>
public static class StructureBonus
{
    private const decimal EngineeringComplexRoleBonus = 0.01m;

    private static readonly Dictionary<int, string> UpwellNames = new()
    {
        [35825] = "Raitaru",
        [35826] = "Azbel",
        [35827] = "Sotiyo",
        [35832] = "Astrahus",
        [35833] = "Fortizar",
        [35834] = "Keepstar",
        [35835] = "Athanor",
        [35836] = "Tatara",
    };

    private static readonly HashSet<int> EngineeringComplexes = [35825, 35826, 35827];

    private static readonly HashSet<int> Refineries = [35835, 35836];

    /// <summary>The name of a common Upwell structure type, or null for any other type.</summary>
    public static string? TypeName(int structureTypeId)
    {
        return UpwellNames.GetValueOrDefault(structureTypeId);
    }

    // EVE shows a security above 0.0 and below 0.05 as 0.1, so every positive value outside high security is low security.
    public static SecurityBand BandOf(decimal security)
    {
        if (security >= 0.45m)
        {
            return SecurityBand.HighSec;
        }

        return security > 0m ? SecurityBand.LowSec : SecurityBand.NullSecOrWormhole;
    }

    public static decimal RoleBonus(int structureTypeId)
    {
        return EngineeringComplexes.Contains(structureTypeId) ? EngineeringComplexRoleBonus : 0m;
    }

    public static decimal RigBonus(RigTier rig)
    {
        return rig switch
        {
            RigTier.Tech1 => 0.02m,
            RigTier.Tech2 => 0.024m,
            _ => 0m,
        };
    }

    public static decimal SecurityMultiplier(int structureTypeId, SecurityBand band)
    {
        if (Refineries.Contains(structureTypeId))
        {
            return band switch
            {
                SecurityBand.LowSec => 1m,
                SecurityBand.NullSecOrWormhole => 1.1m,
                _ => 0m,
            };
        }

        return band switch
        {
            SecurityBand.LowSec => 1.9m,
            SecurityBand.NullSecOrWormhole => 2.1m,
            _ => 1m,
        };
    }

    /// <summary>The factor, or null when a rig is fitted but the security of the system is unknown.</summary>
    public static decimal? MaterialFactor(int structureTypeId, RigTier rig, decimal? security)
    {
        var role = 1m - RoleBonus(structureTypeId);

        if (rig == RigTier.None)
        {
            return role;
        }

        if (security is not { } known)
        {
            return null;
        }

        return role * (1m - RigBonus(rig) * SecurityMultiplier(structureTypeId, BandOf(known)));
    }
}
