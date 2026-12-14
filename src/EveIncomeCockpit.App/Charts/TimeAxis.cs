using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// The time axis of a course chart: one slot per hour, day or week from the first to the last column with data,
/// the label of every slot and the axis title. Columns without data stay empty slots, so gaps show as gaps.
/// </summary>
internal sealed class TimeAxis(DateTime first, DateTime last, BucketSize size)
{
    public int Count { get; } = TimeBuckets.Distance(first, last, size) + 1;

    public int IndexOf(DateTime start)
    {
        return TimeBuckets.Distance(first, start, size);
    }

    /// <summary>What one slot stands for, written under the labels.</summary>
    public string Title => UiText.ChartTimeTitle(size, first.Date != last.Date);

    // Hours of one day need no date; hours over two days do. The title says that a week label is its first day.
    public string Label(int index)
    {
        var start = StartOf(index);
        var day = UiText.Day(DateOnly.FromDateTime(start));

        return size switch
        {
            BucketSize.Hour when first.Date == last.Date => UiText.Hour(start),
            BucketSize.Hour => $"{day} {UiText.Hour(start)}",
            _ => day,
        };
    }

    private DateTime StartOf(int index)
    {
        return size switch
        {
            BucketSize.Hour => first.AddHours(index),
            BucketSize.Week => first.AddDays(7 * index),
            _ => first.AddDays(index),
        };
    }
}
