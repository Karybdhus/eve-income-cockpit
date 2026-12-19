using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Mining;

/// <summary>
/// The mined value per chart column, from the period's start (or the first ledger day, if that is later) to its end
/// or today. A day without entries is 0: the ledger was read and nothing was mined. The ledger has no time of day, so
/// the columns are days, and weeks (from Monday) once the course spans more than 120 days.
/// </summary>
public static class MiningCourse
{
    private const int DailyUpToDays = 120;

    public static MiningCourseResult Of(IReadOnlyList<MiningDay> days, DateOnly firstLedgerDay, ReportingPeriod period, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(days);
        ArgumentNullException.ThrowIfNull(period);

        if (days.Count == 0)
        {
            return new MiningCourseResult(BucketSize.Day, []);
        }

        var periodStart = FirstDayIn(period);
        var first = periodStart > firstLedgerDay ? periodStart : firstLedgerDay;
        var last = DateOnly.FromDateTime((period.To < now ? period.To.AddTicks(-1) : now).UtcDateTime);
        var size = last.DayNumber - first.DayNumber > DailyUpToDays ? BucketSize.Week : BucketSize.Day;

        var values = days
            .GroupBy(day => StartOf(day.Date, size))
            .ToDictionary(group => group.Key, group => group.Sum(day => day.EstimatedValue));
        var columns = new List<(DateOnly Start, decimal Value)>();

        for (var start = StartOf(first, size); start <= last; start = start.AddDays(size == BucketSize.Week ? 7 : 1))
        {
            columns.Add((start, values.GetValueOrDefault(start)));
        }

        return new MiningCourseResult(size, columns);
    }

    // Ledger days are EVE (UTC) days and count for the period when their start lies in it, like the totals do.
    // A local midnight east of UTC falls on the evening before, so that day is not part of the period.
    private static DateOnly FirstDayIn(ReportingPeriod period)
    {
        var from = period.From.UtcDateTime;
        var day = DateOnly.FromDateTime(from);

        return from.TimeOfDay > TimeSpan.Zero ? day.AddDays(1) : day;
    }

    private static DateOnly StartOf(DateOnly day, BucketSize size)
    {
        return size == BucketSize.Week ? day.AddDays(-(((int)day.DayOfWeek + 6) % 7)) : day;
    }
}

/// <summary>The columns of the mining chart and their width.</summary>
public sealed record MiningCourseResult(BucketSize Size, IReadOnlyList<(DateOnly Start, decimal Value)> Columns);
