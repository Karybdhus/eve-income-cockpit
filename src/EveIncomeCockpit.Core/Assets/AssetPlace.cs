namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The outermost location of an asset: an NPC station, a player structure, or a solar system (in space).
/// </summary>
public sealed record AssetPlace(long LocationId, PlaceKind Kind);
