namespace EveIncomeCockpit.Core.Income;

/// <summary>The width of one column in a course chart.</summary>
public enum BucketSize
{
    Hour,
    Day,
    Week,
}

/// <summary>
/// Splits a period into chart columns a person can compare: hours for a day or two, days up to about four months,
/// weeks beyond. One column for a whole day says nothing; hundreds of day columns shrink to slivers. The span is the
/// part of the period that holds data and has already happened, so "all time" over ten weeks still shows days.
/// Columns start at local clock times, like the dates the user sees.
/// </summary>
public static class TimeBuckets
{
    private static readonly TimeSpan HourlyUpTo = TimeSpan.FromDays(2);
    private static readonly TimeSpan DailyUpTo = TimeSpan.FromDays(120);

    public static BucketSize SizeFor(ReportingPeriod period, IEnumerable<DateTimeOffset> dates, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(dates);

        var inPeriod = dates.Where(period.Contains).ToList();

        if (inPeriod.Count == 0)
        {
            return BucketSize.Day;
        }

        var from = period.From > inPeriod.Min() ? period.From : inPeriod.Min();
        var to = period.To < now ? period.To : now;
        var span = to - from;

        return span <= HourlyUpTo ? BucketSize.Hour : span <= DailyUpTo ? BucketSize.Day : BucketSize.Week;
    }

    /// <summary>The local start of the column that holds <paramref name="at"/>; weeks start on Monday.</summary>
    public static DateTime StartOf(DateTimeOffset at, BucketSize size, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);

        var local = TimeZoneInfo.ConvertTime(at, zone).DateTime;

        return size switch
        {
            BucketSize.Hour => new DateTime(local.Year, local.Month, local.Day, local.Hour, 0, 0, DateTimeKind.Unspecified),
            BucketSize.Day => local.Date,
            _ => local.Date.AddDays(-(((int)local.DayOfWeek + 6) % 7)),
        };
    }

    /// <summary>How many columns <paramref name="start"/> lies after <paramref name="first"/>.</summary>
    public static int Distance(DateTime first, DateTime start, BucketSize size)
    {
        var days = DateOnly.FromDateTime(start).DayNumber - DateOnly.FromDateTime(first).DayNumber;

        return size switch
        {
            BucketSize.Hour => days * 24 + start.Hour - first.Hour,
            BucketSize.Day => days,
            _ => days / 7,
        };
    }
}
