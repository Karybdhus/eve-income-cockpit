namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// The value axis of a chart: round tick values (1, 2 or 5 times a power of ten) that enclose the lowest and highest
/// value and, unless the scale is a close-up, include 0, so every grid line reads as a plain figure such as 500 Mio or 2,0 Mrd.
/// </summary>
public sealed class ValueScale
{
    private static readonly decimal[] Multiples = [1m, 2m, 5m, 10m];

    private ValueScale(decimal bottom, decimal top, decimal step)
    {
        Bottom = bottom;
        Top = top;
        Step = step;
    }

    public decimal Bottom { get; }

    public decimal Top { get; }

    public decimal Step { get; }

    public IReadOnlyList<decimal> Ticks
    {
        get
        {
            var ticks = new List<decimal>();

            for (var tick = Bottom; tick <= Top; tick += Step)
            {
                ticks.Add(tick);
            }

            return ticks;
        }
    }

    /// <summary>
    /// A scale from at most 0 to at least 0 with about <paramref name="steps"/> steps. Rounding both ends out can
    /// leave much empty room; then a few more, finer steps are tried, so the marks keep most of the height.
    /// </summary>
    public static ValueScale Around(decimal lowest, decimal highest, int steps = 4)
    {
        var low = Math.Min(0m, lowest);
        var high = Math.Max(0m, highest);

        if (high - low <= 0m)
        {
            high = 1m;
        }

        return Closest(low, high, steps);
    }

    /// <summary>
    /// A close-up for a line whose course matters more than its height: it need not reach down to 0. It never covers
    /// less than one percent of the value, so a tiny change does not look like a jump.
    /// </summary>
    public static ValueScale Between(decimal lowest, decimal highest, int steps = 4)
    {
        var missing = (Math.Max(Math.Abs(lowest), Math.Abs(highest)) * 0.01m) - (highest - lowest);

        if (missing <= 0m)
        {
            return highest > lowest ? Closest(lowest, highest, steps) : Around(lowest, highest, steps);
        }

        return Closest(lowest - (missing / 2m), highest + (missing / 2m), steps);
    }

    private static ValueScale Closest(decimal low, decimal high, int steps)
    {
        var candidates = Enumerable.Range(steps, 4).Select(count => Fit(low, high, count)).ToList();

        return candidates.FirstOrDefault(scale => scale.Top - scale.Bottom <= (high - low) * 1.3m)
            ?? candidates.MinBy(scale => scale.Top - scale.Bottom)!;
    }

    private static ValueScale Fit(decimal low, decimal high, int steps)
    {
        var step = NiceStep((high - low) / steps);

        return new ValueScale(Math.Floor(low / step) * step, Math.Ceiling(high / step) * step, step);
    }

    // The smallest 1, 2 or 5 times a power of ten that is at least the rough step.
    private static decimal NiceStep(decimal rough)
    {
        var power = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)rough)));

        foreach (var multiple in Multiples)
        {
            if (multiple * power >= rough)
            {
                return multiple * power;
            }
        }

        return 10m * power;
    }
}
