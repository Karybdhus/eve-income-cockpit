namespace EveIncomeCockpit.Core.Ratting;

/// <summary>How many NPCs of one type a bounty paid for.</summary>
public sealed record NpcKill(int TypeId, int Count);
