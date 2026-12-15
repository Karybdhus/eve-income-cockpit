namespace EveIncomeCockpit.Core.Incursions;

/// <summary>
/// The known gross payouts per site, the one place to correct them once real payouts confirm or change the values
/// (researched 2026-12-15, not yet seen in own data). A payout names its site only on an exact match; any other amount
/// has no site type, it is never guessed. Several amounts of one site are the payouts of different fleet sizes.
/// </summary>
public static class IncursionSites
{
    private static readonly Dictionary<decimal, IncursionSite> ByGross = new()
    {
        [3_500_000m] = new(IncursionSiteKind.Staging, IncursionSpace.HighSec),
        [10_395_000m] = new(IncursionSiteKind.Vanguard, IncursionSpace.HighSec),
        [9_615_375m] = new(IncursionSiteKind.Vanguard, IncursionSpace.HighSec),
        [8_783_775m] = new(IncursionSiteKind.Vanguard, IncursionSpace.HighSec),
        [7_900_200m] = new(IncursionSiteKind.Vanguard, IncursionSpace.HighSec),
        [18_200_000m] = new(IncursionSiteKind.Assault, IncursionSpace.HighSec),
        [16_835_000m] = new(IncursionSiteKind.Assault, IncursionSpace.HighSec),
        [15_379_000m] = new(IncursionSiteKind.Assault, IncursionSpace.HighSec),
        [31_500_000m] = new(IncursionSiteKind.Headquarters, IncursionSpace.HighSec),
        [63_000_000m] = new(IncursionSiteKind.Mothership, IncursionSpace.HighSec),
        [15_000_000m] = new(IncursionSiteKind.Vanguard, IncursionSpace.LowOrNullSec),
        [13_875_000m] = new(IncursionSiteKind.Vanguard, IncursionSpace.LowOrNullSec),
        [12_674_000m] = new(IncursionSiteKind.Vanguard, IncursionSpace.LowOrNullSec),
        [26_000_000m] = new(IncursionSiteKind.Assault, IncursionSpace.LowOrNullSec),
        [45_000_000m] = new(IncursionSiteKind.Headquarters, IncursionSpace.LowOrNullSec),
        [90_000_000m] = new(IncursionSiteKind.Mothership, IncursionSpace.LowOrNullSec),
    };

    public static IncursionSite? Match(decimal gross)
    {
        return ByGross.GetValueOrDefault(gross);
    }
}
