using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// The time axis of a course chart: one slot per hour, day or week from the first to the last column with data,
/// and the labels of both ends. Columns without data stay empty slots, so gaps show as gaps.
/// </summary>
internal sealed class TimeAxis(DateTime first, DateTime last, BucketSize size)
{
    public int Count { get; } = TimeBuckets.Distance(first, last, size) + 1;

    public int IndexOf(DateTime start)
    {
        return TimeBuckets.Distance(first, start, size);
    }

    public string FirstLabel => Label(first);

    public string LastLabel => Label(last);

    // Hours of one day need no date; hours over two days do.
    private string Label(DateTime start)
    {
        var day = UiText.Day(DateOnly.FromDateTime(start));

        return size switch
        {
            BucketSize.Hour when first.Date == last.Date => UiText.Hour(start),
            BucketSize.Hour => $"{day} {UiText.Hour(start)}",
            BucketSize.Week => UiText.WeekOf(day),
            _ => day,
        };
    }
}
