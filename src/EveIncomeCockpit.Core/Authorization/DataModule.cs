namespace EveIncomeCockpit.Core.Authorization;

/// <summary>
/// A group of ESI data the user enables per character. Enabling it is the only moment its scopes are requested.
/// Pages that derive their figures from this data (ratting and trading from the wallet) have no module of their own.
/// Stored by name, so removed values of older versions are skipped when read.
/// </summary>
public enum DataModule
{
    Income,
    Contracts,
    Mining,
    Industry,
    Assets,
    FeeBasis,
    PlanetaryIndustry,
    Corporation,

    /// <summary>Loyalty point balances, for the CONCORD points incursions pay besides ISK.</summary>
    Incursions,
}
