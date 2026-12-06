namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// A reporting window [From, To). Calendar days start at local midnight in the user's time zone, so days
/// match the dates the user sees; daylight saving days with 23 or 25 hours are handled by the zone rules.
/// </summary>
public sealed record ReportingPeriod(DateTimeOffset From, DateTimeOffset To)
{
    public bool Contains(DateTimeOffset time)
    {
        return time >= From && time < To;
    }

    /// <summary>The window of the same length right before this one; null for "all time", which has nothing before it.</summary>
    public ReportingPeriod? Previous()
    {
        return From == DateTimeOffset.MinValue ? null : new ReportingPeriod(From - (To - From), From);
    }

    /// <summary>The last <paramref name="days"/> calendar days including today.</summary>
    public static ReportingPeriod LastDays(int days, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);
        ArgumentNullException.ThrowIfNull(zone);

        var today = TimeZoneInfo.ConvertTime(now, zone).Date;
        var from = Midnight(today.AddDays(1 - days), zone);
        var to = Midnight(today.AddDays(1), zone);

        return new ReportingPeriod(from, to);
    }

    /// <summary>Everything stored up to the end of today.</summary>
    public static ReportingPeriod AllTime(DateTimeOffset now, TimeZoneInfo zone)
    {
        return new ReportingPeriod(DateTimeOffset.MinValue, LastDays(1, now, zone).To);
    }

    /// <summary>A calendar month, from the 1st at local midnight to the 1st of the next month.</summary>
    public static ReportingPeriod Month(int year, int month, TimeZoneInfo zone)
    {
        var first = new DateTime(year, month, 1);

        return new ReportingPeriod(Midnight(first, zone), Midnight(first.AddMonths(1), zone));
    }

    /// <summary>From the start of <paramref name="firstDay"/> to the end of <paramref name="lastDay"/>, both included.</summary>
    public static ReportingPeriod Days(DateOnly firstDay, DateOnly lastDay, TimeZoneInfo zone)
    {
        if (lastDay < firstDay)
        {
            (firstDay, lastDay) = (lastDay, firstDay);
        }

        return new ReportingPeriod(
            Midnight(firstDay.ToDateTime(TimeOnly.MinValue), zone),
            Midnight(lastDay.AddDays(1).ToDateTime(TimeOnly.MinValue), zone));
    }

    /// <summary>The local calendar month a point in time falls into.</summary>
    public static (int Year, int Month) MonthOf(DateTimeOffset time, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(time, zone);

        return (local.Year, local.Month);
    }

    // Where midnight does not exist (a zone that switches clocks at 00:00), the day starts at the first
    // valid moment after it.
    private static DateTimeOffset Midnight(DateTime day, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);

        var local = DateTime.SpecifyKind(day, DateTimeKind.Unspecified);

        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(30);
        }

        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }
}
