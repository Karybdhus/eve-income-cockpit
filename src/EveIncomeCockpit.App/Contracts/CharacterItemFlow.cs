namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// Units of one item type an own character received (positive) or gave away (negative) at one moment.
/// </summary>
public sealed record CharacterItemFlow(long CharacterId, int TypeId, long Quantity, DateTimeOffset At);
