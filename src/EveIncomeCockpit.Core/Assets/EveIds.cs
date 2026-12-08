namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Fixed ids from CCP's static data that the asset rules depend on.
/// </summary>
public static class EveIds
{
    public const int CategoryMaterial = 4;
    public const int CategoryShip = 6;
    public const int CategoryModule = 7;
    public const int CategoryBlueprint = 9;

    // NPCs and other space objects: never an item anyone can hand over.
    public const int CategoryEntity = 11;

    public const int CategoryDrone = 18;
    public const int CategoryImplant = 20;
    public const int CategoryAsteroid = 25;
    public const int CategorySubsystem = 32;
    public const int CategoryPlanetaryResources = 42;
    public const int CategoryPlanetaryCommodities = 43;
    public const int CategoryFighter = 87;

    public const int GroupBooster = 303;

    /// <summary>
    /// Lore items from data and relic sites: Carbon, Janitors and Marines, ancient artifacts and materials such as
    /// the Takmahl and Yan Jung pieces, ancient data and Sleeper components.
    /// </summary>
    public static readonly IReadOnlyList<int> HackingLoreGroups = [280, 283, 528, 530, 733, 880];

    public const int MetaGroupStoryline = 3;
    public const int MetaGroupFaction = 4;
    public const int MetaGroupOfficer = 5;
    public const int MetaGroupDeadspace = 6;
    public const int MetaGroupAbyssal = 15;

    public const int TypeLargeSkillInjector = 40520;
    public const int TypeSmallSkillInjector = 45635;

    public const int RegionTheForge = 10000002;
    public const long StationJita44 = 60003760;

    // NPC station ids; player structures use ids far above.
    public const long FirstNpcStationId = 60_000_000;
    public const long LastNpcStationId = 63_999_999;
}
