using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// The wealth history: secured wealth and sell orders together as one calm line with a figure at both ends. The value
/// axis is a close-up and need not start at 0.
/// Stretches without measurement, and stretches across unknown points, are drawn dashed instead of as a
/// trend. The time axis spans the chosen period, so a long period shows where nothing was measured yet.
/// Scales with its card inside the shared axes (<see cref="ChartAxes"/>).
/// </summary>
public sealed class WealthHistoryChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<WealthPoint>?> PointsProperty =
        AvaloniaProperty.Register<WealthHistoryChart, IReadOnlyList<WealthPoint>?>(nameof(Points));

    public static readonly StyledProperty<DateTimeOffset?> RangeStartProperty =
        AvaloniaProperty.Register<WealthHistoryChart, DateTimeOffset?>(nameof(RangeStart));

    public static readonly StyledProperty<DateTimeOffset?> RangeEndProperty =
        AvaloniaProperty.Register<WealthHistoryChart, DateTimeOffset?>(nameof(RangeEnd));

    public static readonly StyledProperty<bool> ShowTimesProperty =
        AvaloniaProperty.Register<WealthHistoryChart, bool>(nameof(ShowTimes), defaultValue: true);

    public static readonly StyledProperty<IBrush?> LineBrushProperty =
        AvaloniaProperty.Register<WealthHistoryChart, IBrush?>(nameof(LineBrush));

    public static readonly StyledProperty<IBrush?> MutedBrushProperty =
        AvaloniaProperty.Register<WealthHistoryChart, IBrush?>(nameof(MutedBrush));

    public static readonly StyledProperty<IBrush?> GridBrushProperty =
        AvaloniaProperty.Register<WealthHistoryChart, IBrush?>(nameof(GridBrush));

    public static readonly StyledProperty<IBrush?> StrongBrushProperty =
        AvaloniaProperty.Register<WealthHistoryChart, IBrush?>(nameof(StrongBrush));

    // With only a few measurements every one is marked; more of them would clutter the line.
    private const int FewPoints = 10;

    private const int MostTimeLabels = 8;

    private static readonly int[] HourSteps = [1, 2, 3, 4, 6, 12, 24];

    static WealthHistoryChart()
    {
        AffectsRender<WealthHistoryChart>(PointsProperty, LineBrushProperty, MutedBrushProperty, GridBrushProperty, StrongBrushProperty, RangeStartProperty, RangeEndProperty, ShowTimesProperty);
    }

    public IReadOnlyList<WealthPoint>? Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public DateTimeOffset? RangeStart
    {
        get => GetValue(RangeStartProperty);
        set => SetValue(RangeStartProperty, value);
    }

    public DateTimeOffset? RangeEnd
    {
        get => GetValue(RangeEndProperty);
        set => SetValue(RangeEndProperty, value);
    }

    /// <summary>Hourly views label the axis with times, daily views with dates only.</summary>
    public bool ShowTimes
    {
        get => GetValue(ShowTimesProperty);
        set => SetValue(ShowTimesProperty, value);
    }

    public IBrush? LineBrush
    {
        get => GetValue(LineBrushProperty);
        set => SetValue(LineBrushProperty, value);
    }

    public IBrush? MutedBrush
    {
        get => GetValue(MutedBrushProperty);
        set => SetValue(MutedBrushProperty, value);
    }

    public IBrush? GridBrush
    {
        get => GetValue(GridBrushProperty);
        set => SetValue(GridBrushProperty, value);
    }

    /// <summary>The colour of the two figures at the ends.</summary>
    public IBrush? StrongBrush
    {
        get => GetValue(StrongBrushProperty);
        set => SetValue(StrongBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var known = Points?.Where(point => point.Overall is not null).ToList() ?? [];

        if (known.Count == 0 || !ChartAxes.Fits(Bounds))
        {
            return;
        }

        var scale = ValueScale.Between(known.Min(point => point.Overall!.Value), known.Max(point => point.Overall!.Value));
        var axes = new ChartAxes(Bounds.Size, scale, MutedBrush, GridBrush);
        var frame = new ChartFrame(known, RangeStart, RangeEnd, axes);
        axes.DrawGrid(context);
        DrawLine(context, frame, known.Count);
        DrawEnds(context, frame, axes, known);
        axes.DrawValueAxis(context, UiText.ChartIsk);
        axes.DrawTimeAxis(context, TimeLabels(axes, frame), UiText.ChartMeasuredAt);
    }

    private void DrawLine(DrawingContext context, ChartFrame frame, int knownCount)
    {
        var solid = new Pen(LineBrush, 2, lineCap: PenLineCap.Round);
        var dashed = new Pen(MutedBrush, 1.5) { DashStyle = new DashStyle([4, 4], 0) };
        WealthPoint? previous = null;
        var unknownBetween = false;

        foreach (var point in Points!)
        {
            if (point.Overall is not { } value)
            {
                unknownBetween = previous is not null;
                continue;
            }

            if (previous is not null)
            {
                var pen = point.GapBefore || unknownBetween ? dashed : solid;
                context.DrawLine(pen, frame.At(previous.Time, previous.Overall!.Value), frame.At(point.Time, value));
            }

            if (knownCount <= FewPoints)
            {
                context.DrawEllipse(LineBrush, null, frame.At(point.Time, value), 2.5, 2.5);
            }

            previous = point;
            unknownBetween = false;
        }
    }

    // Only the two ends carry a figure: the course between them is read from the line.
    private void DrawEnds(DrawingContext context, ChartFrame frame, ChartAxes axes, List<WealthPoint> known)
    {
        var (first, last) = (known[0], known[^1]);
        DrawEnd(last, isAbove: true);

        if (known.Count > 1)
        {
            DrawEnd(first, isAbove: known[1].Overall < first.Overall);
        }

        void DrawEnd(WealthPoint point, bool isAbove)
        {
            var position = frame.At(point.Time, point.Overall!.Value);
            context.DrawEllipse(LineBrush, null, position, 4, 4);
            axes.DrawPointLabel(context, position, UiText.ShortIsk(point.Overall.Value), StrongBrush, isAbove);
        }
    }

    // Both ends of the axis and even steps of whole hours or days between them. The day of the right end is named there only.
    private List<(double X, string Label)> TimeLabels(ChartAxes axes, ChartFrame frame)
    {
        var count = Math.Min(axes.TimeLabelRoom(AxisLabel(frame.End)), MostTimeLabels);
        var times = ShowTimes ? WholeHours(frame, count) : WholeDays(frame, count);

        return times.Select(time => (frame.X(time), AxisLabel(time))).ToList();
    }

    private static IEnumerable<DateTimeOffset> WholeHours(ChartFrame frame, int count)
    {
        var first = new DateTimeOffset(frame.Start.ToLocalTime().Date, frame.Start.ToLocalTime().Offset);
        var hours = (frame.End - frame.Start).TotalHours;
        var step = HourSteps.FirstOrDefault(step => hours / step <= count - 1, HourSteps[^1]);

        return Enumerable.Range(1, (int)((frame.End - first).TotalHours / step))
            .Select(index => first.AddHours(index * step))
            .Where(time => time > frame.Start && time < frame.End)
            .Prepend(frame.Start)
            .Append(frame.End);
    }

    private static IEnumerable<DateTimeOffset> WholeDays(ChartFrame frame, int count)
    {
        var first = new DateTimeOffset(frame.Start.ToLocalTime().Date, frame.Start.ToLocalTime().Offset);
        var days = Math.Max(1, (int)Math.Ceiling((frame.End - first).TotalDays));
        var step = Math.Max(1, (int)Math.Ceiling(days / (double)(count - 1)));

        return Enumerable.Range(0, days / step + 1)
            .Select(index => first.AddDays(index * step))
            .Where(day => day > frame.Start && day.Date < frame.End.ToLocalTime().Date)
            .Prepend(frame.Start)
            .Append(frame.End);
    }

    private string AxisLabel(DateTimeOffset time)
    {
        return ShowTimes ? UiText.DateTime(time) : UiText.Date(time);
    }

    /// <summary>Maps time onto the plot of the axes, which map the ISK.</summary>
    private sealed class ChartFrame
    {
        private readonly ChartAxes _axes;
        private readonly double _span;

        public ChartFrame(List<WealthPoint> known, DateTimeOffset? rangeStart, DateTimeOffset? rangeEnd, ChartAxes axes)
        {
            _axes = axes;
            Start = rangeStart is { } from && from < known[0].Time ? from : known[0].Time;
            End = rangeEnd is { } until && until > known[^1].Time ? until : known[^1].Time;
            _span = Math.Max(1, (End - Start).TotalSeconds);
        }

        public DateTimeOffset Start { get; }

        public DateTimeOffset End { get; }

        public double X(DateTimeOffset time)
        {
            return _axes.Area.Left + _axes.Area.Width * (time - Start).TotalSeconds / _span;
        }

        public Point At(DateTimeOffset time, decimal value)
        {
            return new Point(X(time), _axes.Y(value));
        }
    }
}
