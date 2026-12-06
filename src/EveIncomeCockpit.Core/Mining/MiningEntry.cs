namespace EveIncomeCockpit.Core.Mining;

/// <summary>
/// One bucket of CCP's mining ledger: what a character mined of one ore type in one solar system on one UTC day.
/// CCP corrects a bucket in place, so a newer read replaces the quantity instead of adding to it.
/// </summary>
public sealed record MiningEntry(long CharacterId, DateOnly Date, long SolarSystemId, int TypeId, long Quantity)
{
    /// <summary>The start of the UTC day; the ledger tells no time of day.</summary>
    public DateTimeOffset DayStart => new(Date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
