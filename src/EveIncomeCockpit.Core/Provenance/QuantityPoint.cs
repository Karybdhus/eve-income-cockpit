namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// How many units of one item type all of the user's characters owned together at one moment.
/// <see cref="HoldersMeasuredSince"/> is the oldest measurement among the characters counted with units; null when
/// none holds any. An older measurement may still show units that have since moved to another character.
/// </summary>
public sealed record QuantityPoint(DateTimeOffset At, long Quantity)
{
    public DateTimeOffset? HoldersMeasuredSince { get; init; }
}
