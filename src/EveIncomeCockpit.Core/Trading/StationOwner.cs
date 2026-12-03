namespace EveIncomeCockpit.Core.Trading;

/// <summary>The NPC corporation running a station and the faction it belongs to (none for some corporations).</summary>
public sealed record StationOwner(long StationId, long CorporationId, long? FactionId);
