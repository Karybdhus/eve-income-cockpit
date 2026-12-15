namespace EveIncomeCockpit.Core.Incursions;

/// <summary>
/// One incursion payout of one character with the tax booked against it (0 or negative). <see cref="Gross"/> is null
/// for a tax whose payout is not in the journal.
/// </summary>
public sealed record IncursionPayout(DateTimeOffset At, long CharacterId, decimal? Gross, decimal Tax)
{
    public decimal Net => (Gross ?? 0m) + Tax;

    /// <summary>The site the gross amount stands for, only when it matches a known payout exactly.</summary>
    public IncursionSite? Site => Gross is { } gross ? IncursionSites.Match(gross) : null;
}
