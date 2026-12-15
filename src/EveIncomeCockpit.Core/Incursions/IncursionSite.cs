namespace EveIncomeCockpit.Core.Incursions;

/// <summary>The kind of incursion site and the space it lies in, as derived from a payout.</summary>
public sealed record IncursionSite(IncursionSiteKind Kind, IncursionSpace Space);

public enum IncursionSiteKind
{
    Staging,
    Vanguard,
    Assault,
    Headquarters,
    Mothership,
}

public enum IncursionSpace
{
    HighSec,

    /// <summary>Low and null security space pay the same.</summary>
    LowOrNullSec,
}
