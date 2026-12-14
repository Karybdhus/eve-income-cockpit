using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// The wealth history: secured wealth as a line, pending sell-order value as a band on top of it.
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

    static WealthHistoryChart()
    {
        AffectsRender<WealthHistoryChart>(PointsProperty, LineBrushProperty, MutedBrushProperty, GridBrushProperty, RangeStartProperty, RangeEndProperty, ShowTimesProperty);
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

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var known = Points?.Where(point => point.Secured is not null).ToList() ?? [];

        if (known.Count == 0 || !ChartAxes.Fits(Bounds))
        {
            return;
        }

        var top = known.Max(point => point.Secured!.Value + (point.Pending ?? 0m));
        var axes = new ChartAxes(Bounds.Size, ValueScale.Around(0m, top), MutedBrush, GridBrush);
        var frame = new ChartFrame(known, RangeStart, RangeEnd, axes);
        axes.DrawGrid(context);
        DrawPendingBand(context, frame, known);
        DrawLine(context, frame);
        axes.DrawValueAxis(context, UiText.ChartIsk);
        axes.DrawTimeAxis(context, TimeLabels(axes, frame), UiText.ChartMeasuredAt);
    }

    private void DrawPendingBand(DrawingContext context, ChartFrame frame, List<WealthPoint> known)
    {
        var band = LineBrush is ISolidColorBrush solid ? new SolidColorBrush(solid.Color, 0.25) : null;

        for (var index = 1; index < known.Count; index++)
        {
            var (left, right) = (known[index - 1], known[index]);

            if (right.GapBefore || left.Pending is null || right.Pending is null)
            {
                continue;
            }

            var geometry = new PolylineGeometry(
            [
                frame.At(left.Time, left.Secured!.Value),
                frame.At(left.Time, left.Secured.Value + left.Pending.Value),
                frame.At(right.Time, right.Secured!.Value + right.Pending.Value),
                frame.At(right.Time, right.Secured.Value),
            ], isFilled: true);
            context.DrawGeometry(band, null, geometry);
        }
    }

    private void DrawLine(DrawingContext context, ChartFrame frame)
    {
        var solid = new Pen(LineBrush, 2);
        var dashed = new Pen(MutedBrush, 1.5) { DashStyle = new DashStyle([4, 4], 0) };
        WealthPoint? previous = null;
        var unknownBetween = false;

        foreach (var point in Points!)
        {
            if (point.Secured is not { } value)
            {
                unknownBetween = previous is not null;
                continue;
            }

            if (previous is not null)
            {
                var pen = point.GapBefore || unknownBetween ? dashed : solid;
                context.DrawLine(pen, frame.At(previous.Time, previous.Secured!.Value), frame.At(point.Time, value));
            }

            context.DrawEllipse(LineBrush, null, frame.At(point.Time, value), 2.5, 2.5);
            previous = point;
            unknownBetween = false;
        }
    }

    // Both ends of the axis and evenly spread points between them; date labels sit on whole days, so their steps are even.
    private List<(double X, string Label)> TimeLabels(ChartAxes axes, ChartFrame frame)
    {
        var count = axes.TimeLabelRoom(AxisLabel(frame.End));
        var times = ShowTimes ? EvenTimes(frame, count) : WholeDays(frame, count);

        return times.Select(time => (frame.At(time, 0m).X, AxisLabel(time))).ToList();
    }

    private static IEnumerable<DateTimeOffset> EvenTimes(ChartFrame frame, int count)
    {
        var span = frame.End - frame.Start;

        return Enumerable.Range(0, count).Select(index => frame.Start + span * index / (count - 1));
    }

    private static IEnumerable<DateTimeOffset> WholeDays(ChartFrame frame, int count)
    {
        var first = new DateTimeOffset(frame.Start.ToLocalTime().Date, frame.Start.ToLocalTime().Offset);
        var days = Math.Max(1, (int)Math.Ceiling((frame.End - first).TotalDays));
        var step = Math.Max(1, (int)Math.Ceiling(days / (double)(count - 1)));

        return Enumerable.Range(0, days / step + 1)
            .Select(index => first.AddDays(index * step))
            .Where(day => day > frame.Start && day < frame.End)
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

        public Point At(DateTimeOffset time, decimal value)
        {
            var area = _axes.Area;

            return new Point(area.Left + area.Width * (time - Start).TotalSeconds / _span, _axes.Y(value));
        }
    }
}
