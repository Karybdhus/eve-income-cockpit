using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// The wealth history: secured wealth as a line, pending sell-order value as a band on top of it.
/// Stretches without measurement, and stretches across unknown points, are drawn dashed instead of as a
/// trend. The time axis spans the chosen period, so a long period shows where nothing was measured yet.
/// Scales with its card; the top value and both ends of the time axis are labelled.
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

    private const double LabelSpace = 22;
    private const double FontSize = 12;

    static WealthHistoryChart()
    {
        AffectsRender<WealthHistoryChart>(PointsProperty, LineBrushProperty, MutedBrushProperty, RangeStartProperty, RangeEndProperty, ShowTimesProperty);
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

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var known = Points?.Where(point => point.Secured is not null).ToList() ?? [];

        if (known.Count == 0 || Bounds.Width <= 0 || Bounds.Height <= LabelSpace * 2)
        {
            return;
        }

        var frame = new ChartFrame(known, RangeStart, RangeEnd, new Rect(0, LabelSpace, Bounds.Width, Bounds.Height - LabelSpace * 2));
        DrawPendingBand(context, frame, known);
        DrawLine(context, frame);
        DrawLabels(context, frame);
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

    private void DrawLabels(DrawingContext context, ChartFrame frame)
    {
        DrawText(context, UiText.Isk(frame.Top), new Point(0, 0));
        DrawText(context, AxisLabel(frame.Start), new Point(0, Bounds.Height - LabelSpace + 4));

        var last = Text(AxisLabel(frame.End));
        context.DrawText(last, new Point(Bounds.Width - last.Width, Bounds.Height - LabelSpace + 4));
    }

    private string AxisLabel(DateTimeOffset time)
    {
        return ShowTimes ? UiText.DateTime(time) : UiText.Date(time);
    }

    private void DrawText(DrawingContext context, string text, Point origin)
    {
        context.DrawText(Text(text), origin);
    }

    private FormattedText Text(string text)
    {
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, FontSize, MutedBrush);
    }

    /// <summary>Maps time and ISK onto the drawing area; the value axis starts at 0.</summary>
    private sealed class ChartFrame
    {
        private readonly Rect _area;
        private readonly double _span;

        public ChartFrame(List<WealthPoint> known, DateTimeOffset? rangeStart, DateTimeOffset? rangeEnd, Rect area)
        {
            _area = area;
            Start = rangeStart is { } from && from < known[0].Time ? from : known[0].Time;
            End = rangeEnd is { } until && until > known[^1].Time ? until : known[^1].Time;
            _span = Math.Max(1, (End - Start).TotalSeconds);
            Top = Math.Max(1m, known.Max(point => point.Secured!.Value + (point.Pending ?? 0m)));
        }

        public DateTimeOffset Start { get; }

        public DateTimeOffset End { get; }

        public decimal Top { get; }

        public Point At(DateTimeOffset time, decimal value)
        {
            var x = _area.Left + _area.Width * (time - Start).TotalSeconds / _span;
            var y = _area.Bottom - _area.Height * (double)(value / Top);

            return new Point(x, y);
        }
    }
}
