using EveIncomeCockpit.Core.Incursions;
using EveIncomeCockpit.Core.Sessions;

namespace EveIncomeCockpit.Tests.Incursions;

public sealed class IncursionSessionTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_pause_of_thirty_minutes_or_more_starts_a_new_session()
    {
        // 29:59 after the previous payout continues, exactly 30:00 after it starts anew.
        var times = new[] { Start, Start.AddMinutes(10), Start.AddMinutes(10).AddSeconds(29 * 60 + 59), Start.AddMinutes(69).AddSeconds(59), Start.AddMinutes(120) };

        var sessions = GapSessions.Split(times, time => time, TimeSpan.FromMinutes(30));

        Assert.Equal([3, 1, 1], sessions.Select(session => session.Count));
    }

    // Three sites 10 minutes apart paying 10M net each: two sites' income over 20 minutes is 60M per hour.
    [Fact]
    public void The_rate_is_the_average_payout_per_site_over_the_average_time_between_sites()
    {
        var session = IncursionSession.Of([Paid(0, 10_000_000m), Paid(10, 10_000_000m), Paid(20, 10_000_000m)]).Single();

        Assert.Equal(3, session.Finishes);
        Assert.Equal(20_000_000m, session.RatedIncome);
        Assert.Equal(60_000_000m, Math.Round(session.PerHour!.Value, 2));
    }

    // Two own characters in one fleet are paid at the same moment: one site finished, not two.
    [Fact]
    public void Payouts_of_several_characters_within_a_minute_are_one_finished_site()
    {
        var session = IncursionSession.Of([Paid(0, 10_000_000m), Paid(0, 10_000_000m, character: 2), Paid(10, 10_000_000m), Paid(10, 10_000_000m, character: 2)]).Single();

        Assert.Equal(2, session.Finishes);
        Assert.Equal(120_000_000m, Math.Round(session.PerHour!.Value, 2));
    }

    [Fact]
    public void A_session_with_one_site_has_no_rate_and_the_total_rate_weights_by_duration()
    {
        var sessions = IncursionSession.Of([Paid(0, 10_000_000m), Paid(10, 10_000_000m), Paid(120, 30_000_000m), Paid(240, 5_000_000m), Paid(270 - 1, 5_000_000m), Paid(300 - 2, 5_000_000m)]);

        Assert.Equal(3, sessions.Count);
        Assert.Null(sessions[1].PerHour);

        // One of two sites (10M) over 10 minutes and two of three sites (10M) over 58 minutes: 20M in 68 minutes.
        Assert.Equal(Math.Round(20_000_000m * 60m / 68m, 2), Math.Round(IncursionSession.PerHourOf(sessions)!.Value, 2));
        Assert.Null(IncursionSession.PerHourOf([sessions[1]]));
    }

    private static IncursionPayout Paid(int minutes, decimal net, long character = 1)
    {
        return new IncursionPayout(Start.AddMinutes(minutes), character, net, 0m);
    }
}
