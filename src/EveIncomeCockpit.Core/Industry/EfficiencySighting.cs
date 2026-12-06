namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// One material/time efficiency a blueprint item was seen with, and the span it was seen over.
/// </summary>
public sealed record EfficiencySighting(long ItemId, int MaterialEfficiency, int TimeEfficiency, bool IsCopy, DateTimeOffset FirstSeen, DateTimeOffset LastSeen);
