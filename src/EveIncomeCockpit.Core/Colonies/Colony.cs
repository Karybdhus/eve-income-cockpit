namespace EveIncomeCockpit.Core.Colonies;

/// <summary>
/// One planetary colony as ESI last reported it. <see cref="LastUpdate"/> is when the game last updated the colony,
/// not when it was read: the pins and contents are as of that moment.
/// </summary>
public sealed record Colony(long CharacterId, long PlanetId, long SolarSystemId, string PlanetType, int UpgradeLevel, DateTimeOffset LastUpdate, IReadOnlyList<ColonyPin> Pins)
{
    /// <summary>False for colonies stored before cycle starts were kept: then no factory state is known until the next read.</summary>
    public bool CyclesKnown { get; init; } = true;
}

/// <summary>
/// One structure of a colony. An extractor has a product and an expiry; a factory has a schematic. Contents are what
/// the pin held at the colony's last update.
/// </summary>
public sealed record ColonyPin(long PinId, int TypeId, int? ProductTypeId, int? SchematicId, DateTimeOffset? ExpiryTime, IReadOnlyList<PinContent> Contents)
{
    public bool IsExtractor => ProductTypeId is not null;

    public bool IsFactory => SchematicId is not null;

    /// <summary>When the pin last started a cycle; null when it never ran.</summary>
    public DateTimeOffset? LastCycleStart { get; init; }

    /// <summary>The extractor's reported yield; null for other pins.</summary>
    public ExtractorRate? Extraction { get; init; }
}

/// <summary>Units of one item type in a pin.</summary>
public sealed record PinContent(int TypeId, long Amount);
