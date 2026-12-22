namespace EveIncomeCockpit.Core.Provenance;

/// <summary>Units of one item type that went from one own character to another in a direct trade.</summary>
public sealed record ItemMove(long From, long To, int TypeId, long Quantity, DateTimeOffset At);
