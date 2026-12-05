namespace EveIncomeCockpit.App.Ratting;

/// <summary>A special drop: when it appeared, what and how many, and its Jita value (null without a price).</summary>
public sealed record DropHighlight(DateTimeOffset FirstSeen, string Item, long Quantity, decimal? Value);
