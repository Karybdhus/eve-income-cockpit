namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// A reporting window [From, To). Calendar days start at midnight Berlin time, as in the old app.
/// </summary>
public sealed record ReportingPeriod(DateTimeOffset From, DateTimeOffset To)
{
    private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

    /// <summary>The last <paramref name="days"/> calendar days including today.</summary>
    public static ReportingPeriod LastDays(int days, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);

        var today = TimeZoneInfo.ConvertTime(now, Berlin).Date;
        var from = BerlinMidnight(today.AddDays(1 - days));
        var to = BerlinMidnight(today.AddDays(1));

        return new ReportingPeriod(from, to);
    }

    /// <summary>Everything stored up to the end of today.</summary>
    public static ReportingPeriod AllTime(DateTimeOffset now)
    {
        return new ReportingPeriod(DateTimeOffset.MinValue, LastDays(1, now).To);
    }

    /// <summary>A calendar month, from the 1st at midnight Berlin to the 1st of the next month.</summary>
    public static ReportingPeriod Month(int year, int month)
    {
        var first = new DateTime(year, month, 1);

        return new ReportingPeriod(BerlinMidnight(first), BerlinMidnight(first.AddMonths(1)));
    }

    /// <summary>From the start of <paramref name="firstDay"/> to the end of <paramref name="lastDay"/>, both included.</summary>
    public static ReportingPeriod Days(DateOnly firstDay, DateOnly lastDay)
    {
        if (lastDay < firstDay)
        {
            (firstDay, lastDay) = (lastDay, firstDay);
        }

        return new ReportingPeriod(
            BerlinMidnight(firstDay.ToDateTime(TimeOnly.MinValue)),
            BerlinMidnight(lastDay.AddDays(1).ToDateTime(TimeOnly.MinValue)));
    }

    /// <summary>The Berlin calendar month a point in time falls into.</summary>
    public static (int Year, int Month) MonthOf(DateTimeOffset time)
    {
        var local = TimeZoneInfo.ConvertTime(time, Berlin);

        return (local.Year, local.Month);
    }

    private static DateTimeOffset BerlinMidnight(DateTime day)
    {
        var local = DateTime.SpecifyKind(day, DateTimeKind.Unspecified);

        return new DateTimeOffset(local, Berlin.GetUtcOffset(local));
    }
}
