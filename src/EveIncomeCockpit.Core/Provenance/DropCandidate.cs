namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Units of a watched item type that appeared and stayed without any purchase to explain them. This is a
/// candidate for review, never an automatic drop: it could also be a gift or a purchase outside ESI's view.
/// </summary>
public sealed record DropCandidate(int TypeId, long Quantity, DateTimeOffset FirstSeen);
