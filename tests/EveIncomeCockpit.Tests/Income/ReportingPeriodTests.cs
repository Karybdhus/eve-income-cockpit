using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Tests.Income;

public sealed class ReportingPeriodTests
{
    private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    [Fact]
    public void The_previous_period_has_the_same_length_and_all_time_has_none()
    {
        var now = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);

        var previous = ReportingPeriod.LastDays(7, now, Berlin).Previous();

        Assert.Equal(new DateTimeOffset(2026, 11, 19, 0, 0, 0, TimeSpan.FromHours(1)), previous!.From);
        Assert.Equal(new DateTimeOffset(2026, 11, 26, 0, 0, 0, TimeSpan.FromHours(1)), previous.To);
        Assert.Null(ReportingPeriod.AllTime(now, Berlin).Previous());
    }

    [Fact]
    public void Days_start_at_local_midnight_and_include_today()
    {
        var now = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);

        var period = ReportingPeriod.LastDays(7, now, Berlin);

        Assert.Equal(new DateTimeOffset(2026, 11, 26, 0, 0, 0, TimeSpan.FromHours(1)), period.From);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.FromHours(1)), period.To);
    }

    [Fact]
    public void Late_utc_evening_already_belongs_to_the_next_local_day_east_of_utc()
    {
        var now = new DateTimeOffset(2026, 12, 1, 23, 30, 0, TimeSpan.Zero);

        var period = ReportingPeriod.LastDays(1, now, Berlin);

        Assert.Equal(new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.FromHours(1)), period.From);
    }

    [Fact]
    public void The_same_moment_is_still_the_previous_day_west_of_utc()
    {
        var now = new DateTimeOffset(2026, 12, 2, 3, 0, 0, TimeSpan.Zero);

        var period = ReportingPeriod.LastDays(1, now, NewYork);

        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromHours(-5)), period.From);
        Assert.Equal((2026, 12), ReportingPeriod.MonthOf(now, NewYork));
    }

    [Fact]
    public void All_time_covers_everything_stored_up_to_the_end_of_today()
    {
        var now = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);

        var period = ReportingPeriod.AllTime(now, Berlin);

        Assert.Equal(DateTimeOffset.MinValue, period.From);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.FromHours(1)), period.To);
    }

    [Fact]
    public void Summer_time_is_respected()
    {
        var now = new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);

        var period = ReportingPeriod.LastDays(1, now, Berlin);

        Assert.Equal(new DateTimeOffset(2026, 7, 15, 0, 0, 0, TimeSpan.FromHours(2)), period.From);
    }
}
