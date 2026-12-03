namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// How many units of one item type all of the user's characters owned together at one moment.
/// </summary>
public sealed record QuantityPoint(DateTimeOffset At, long Quantity);
