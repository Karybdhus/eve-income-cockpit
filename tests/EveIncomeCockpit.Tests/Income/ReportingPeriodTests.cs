using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Tests.Income;

public sealed class ReportingPeriodTests
{
    [Fact]
    public void Days_start_at_midnight_berlin_time_and_include_today()
    {
        var now = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);

        var period = ReportingPeriod.LastDays(7, now);

        Assert.Equal(new DateTimeOffset(2026, 11, 26, 0, 0, 0, TimeSpan.FromHours(1)), period.From);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.FromHours(1)), period.To);
    }

    [Fact]
    public void Late_utc_evening_already_belongs_to_the_next_berlin_day()
    {
        var now = new DateTimeOffset(2026, 12, 1, 23, 30, 0, TimeSpan.Zero);

        var period = ReportingPeriod.LastDays(1, now);

        Assert.Equal(new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.FromHours(1)), period.From);
    }

    [Fact]
    public void All_time_covers_everything_stored_up_to_the_end_of_today()
    {
        var now = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);

        var period = ReportingPeriod.AllTime(now);

        Assert.Equal(DateTimeOffset.MinValue, period.From);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.FromHours(1)), period.To);
    }

    [Fact]
    public void Summer_time_is_respected()
    {
        var now = new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);

        var period = ReportingPeriod.LastDays(1, now);

        Assert.Equal(new DateTimeOffset(2026, 7, 15, 0, 0, 0, TimeSpan.FromHours(2)), period.From);
    }
}
