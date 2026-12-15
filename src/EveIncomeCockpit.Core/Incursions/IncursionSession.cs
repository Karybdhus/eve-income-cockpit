using EveIncomeCockpit.Core.Sessions;

namespace EveIncomeCockpit.Core.Incursions;

/// <summary>
/// Payouts of all characters less than <see cref="Gap"/> apart. Payouts within <see cref="SameSite"/> are one finished
/// site (several characters of one fleet are paid together). A payout comes at the end of a site, so the time from the
/// first to the last finish covers one site less than the session paid for: the hourly rate is the average payout per
/// finished site over the average time between two finishes. A session with one finish has no rate.
/// </summary>
public sealed record IncursionSession(IReadOnlyList<IncursionPayout> Payouts, int Finishes)
{
    public static readonly TimeSpan Gap = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan SameSite = TimeSpan.FromMinutes(1);

    public DateTimeOffset Start => Payouts[0].At;

    public DateTimeOffset End => Payouts[^1].At;

    public TimeSpan Duration => End - Start;

    public decimal Net => Payouts.Sum(payout => payout.Net);

    public bool HasRate => Finishes > 1 && Duration > TimeSpan.Zero;

    /// <summary>The part of the net income the measured duration stands for: all finishes but one.</summary>
    public decimal RatedIncome => HasRate ? Net * (Finishes - 1) / Finishes : 0m;

    public decimal? PerHour => HasRate ? RatedIncome / Hours : null;

    private decimal Hours => (decimal)Duration.Ticks / TimeSpan.TicksPerHour;

    public static IReadOnlyList<IncursionSession> Of(IEnumerable<IncursionPayout> payouts)
    {
        ArgumentNullException.ThrowIfNull(payouts);

        return GapSessions.Split(payouts, payout => payout.At, Gap)
            .Select(session => new IncursionSession(session, GapSessions.Split(session, payout => payout.At, SameSite).Count))
            .ToList();
    }

    /// <summary>ISK per hour over all sessions with a rate, weighted by their duration; null when none has one.</summary>
    public static decimal? PerHourOf(IReadOnlyList<IncursionSession> sessions)
    {
        ArgumentNullException.ThrowIfNull(sessions);

        var rated = sessions.Where(session => session.HasRate).ToList();
        var hours = rated.Sum(session => session.Hours);

        return hours > 0m ? rated.Sum(session => session.RatedIncome) / hours : null;
    }
}
