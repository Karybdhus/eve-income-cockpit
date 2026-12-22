namespace EveIncomeCockpit.Core.Trading;

/// <summary>A closed sell order: when it was first placed, its last price change and the units it never sold.</summary>
public sealed record ClosedListing(long CharacterId, int TypeId, DateTimeOffset FirstPlaced, DateTimeOffset LastIssued, long Unsold);
