using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Tests.Income;

public sealed class TimeBucketsTests
{
    private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 20, 0, 0, TimeSpan.Zero);

    // One column for a whole day says nothing (user, 2026-12-12).
    [Fact]
    public void A_day_is_shown_by_hour_a_month_by_day_and_a_year_by_week()
    {
        var today = ReportingPeriod.LastDays(1, Now, Berlin);
        var month = ReportingPeriod.LastDays(30, Now, Berlin);
        var year = ReportingPeriod.LastDays(365, Now, Berlin);

        Assert.Equal(BucketSize.Hour, TimeBuckets.SizeFor(today, [Now.AddHours(-3)], Now));
        Assert.Equal(BucketSize.Day, TimeBuckets.SizeFor(month, [Now.AddDays(-20)], Now));
        Assert.Equal(BucketSize.Week, TimeBuckets.SizeFor(year, [Now.AddDays(-300)], Now));
    }

    [Fact]
    public void All_time_with_ten_weeks_of_data_still_shows_days()
    {
        var all = ReportingPeriod.AllTime(Now, Berlin);

        Assert.Equal(BucketSize.Day, TimeBuckets.SizeFor(all, [Now.AddDays(-70), Now.AddDays(-1)], Now));
    }

    [Fact]
    public void Columns_start_at_local_hours_days_and_mondays()
    {
        var at = new DateTimeOffset(2026, 12, 10, 23, 30, 0, TimeSpan.Zero);

        Assert.Equal(new DateTime(2026, 12, 11, 0, 0, 0), TimeBuckets.StartOf(at, BucketSize.Hour, Berlin));
        Assert.Equal(new DateTime(2026, 12, 11), TimeBuckets.StartOf(at, BucketSize.Day, Berlin));
        Assert.Equal(new DateTime(2026, 12, 7), TimeBuckets.StartOf(at, BucketSize.Week, Berlin));
        Assert.Equal(25, TimeBuckets.Distance(new DateTime(2026, 12, 10, 23, 0, 0), new DateTime(2026, 12, 12, 0, 0, 0), BucketSize.Hour));
    }
}
