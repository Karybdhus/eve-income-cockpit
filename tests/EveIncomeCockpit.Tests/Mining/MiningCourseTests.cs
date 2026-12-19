using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Mining;

namespace EveIncomeCockpit.Tests.Mining;

public sealed class MiningCourseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Days_without_mining_up_to_today_are_zero_columns()
    {
        var period = ReportingPeriod.LastDays(30, Now, TimeZoneInfo.Utc);

        var course = MiningCourse.Of([new MiningDay(new DateOnly(2026, 11, 28), 50m, 5)], new DateOnly(2026, 9, 1), period, Now);

        Assert.Equal(BucketSize.Day, course.Size);
        Assert.Equal(period.From.Date, course.Columns[0].Start.ToDateTime(TimeOnly.MinValue));
        Assert.Equal(new DateOnly(2026, 12, 19), course.Columns[^1].Start);
        Assert.Equal(50m, course.Columns.Sum(column => column.Value));
    }

    // Local midnight in UTC+1 is 23:00 UTC the day before; that UTC day is outside the period totals and the chart.
    [Fact]
    public void The_course_starts_on_the_first_eve_day_inside_the_local_period()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1");
        var period = ReportingPeriod.LastDays(30, Now, zone);

        var course = MiningCourse.Of([new MiningDay(new DateOnly(2026, 11, 28), 50m, 5)], new DateOnly(2026, 9, 1), period, Now);

        Assert.Equal(new DateOnly(2026, 11, 20), course.Columns[0].Start);
        Assert.True(period.Contains(new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void A_course_before_the_first_ledger_day_starts_there()
    {
        var period = ReportingPeriod.LastDays(30, Now, TimeZoneInfo.Utc);

        var course = MiningCourse.Of([new MiningDay(new DateOnly(2026, 12, 10), 50m, 5)], new DateOnly(2026, 12, 8), period, Now);

        Assert.Equal(new DateOnly(2026, 12, 8), course.Columns[0].Start);
        Assert.Equal(12, course.Columns.Count);
    }

    [Fact]
    public void More_than_120_days_become_weeks_starting_on_monday()
    {
        var period = new ReportingPeriod(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero), Now);
        List<MiningDay> days = [new(new DateOnly(2026, 12, 16), 10m, 1), new(new DateOnly(2026, 12, 18), 5m, 1)];

        var course = MiningCourse.Of(days, new DateOnly(2026, 6, 1), period, Now);

        Assert.Equal(BucketSize.Week, course.Size);
        Assert.All(course.Columns, column => Assert.Equal(DayOfWeek.Monday, column.Start.DayOfWeek));
        Assert.Equal((new DateOnly(2026, 12, 14), 15m), course.Columns[^1]);
    }

    [Fact]
    public void Without_mining_in_the_period_there_are_no_columns()
    {
        var course = MiningCourse.Of([], new DateOnly(2026, 9, 1), ReportingPeriod.LastDays(7, Now, TimeZoneInfo.Utc), Now);

        Assert.Empty(course.Columns);
    }
}
