namespace EveIncomeCockpit.Core.Authorization;

/// <summary>
/// A feature the user enables per character. Enabling it is the only moment its scopes are requested.
/// </summary>
public enum DataModule
{
    Income,
    Contracts,
    Mining,
    Ratting,
    Sales,
    Industry,
    Assets,
    FeeBasis,
    LocationNames,
    PlanetaryIndustry,
    SkillQueue,
    Implants,
    Clones,
    StructureMarkets,
    Corporation,
}
