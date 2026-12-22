using System.Globalization;

using Avalonia;
using Avalonia.Media;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// The frame every course chart shares: a value axis on the left with round ISK steps and faint grid lines, its unit
/// above it, time labels under the plot and the time axis title below them. Charts draw their marks into
/// <see cref="Area"/>; labels never overlap, so a narrow card shows fewer of them instead of a jumble.
/// </summary>
internal sealed class ChartAxes
{
    public const double MinimumHeight = TitleSpace + LabelSpace * 2 + 40;

    private const double FontSize = 12;
    private const double TitleSpace = 30;
    private const double LabelSpace = 22;
    private const double GutterGap = 8;
    private const double LabelGap = 24;

    private readonly Size _bounds;
    private readonly ValueScale _scale;
    private readonly IBrush? _textBrush;
    private readonly IBrush? _gridBrush;

    public ChartAxes(Size bounds, ValueScale scale, IBrush? textBrush, IBrush? gridBrush)
    {
        _bounds = bounds;
        _scale = scale;
        _textBrush = textBrush;
        _gridBrush = gridBrush;

        var gutter = scale.Ticks.Max(tick => Text(UiText.AxisIsk(tick)).Width) + GutterGap;
        Area = new Rect(gutter, TitleSpace, Math.Max(1, bounds.Width - gutter), Math.Max(1, bounds.Height - TitleSpace - LabelSpace * 2));
    }

    /// <summary>The plot itself, inside the axes.</summary>
    public Rect Area { get; }

    public static bool Fits(Rect bounds)
    {
        return bounds.Width > 0 && bounds.Height > MinimumHeight;
    }

    public double Y(decimal value)
    {
        return Area.Bottom - Area.Height * (double)((value - _scale.Bottom) / (_scale.Top - _scale.Bottom));
    }

    /// <summary>Grid lines behind the marks; the zero line comes later, on top of them.</summary>
    public void DrawGrid(DrawingContext context)
    {
        var pen = new Pen(_gridBrush, 1);

        foreach (var tick in _scale.Ticks.Where(tick => tick != 0m))
        {
            var y = Math.Round(Y(tick)) + 0.5;
            context.DrawLine(pen, new Point(Area.Left, y), new Point(Area.Right, y));
        }
    }

    /// <summary>The zero line, the value labels and the unit above them.</summary>
    public void DrawValueAxis(DrawingContext context, string title)
    {
        if (_scale.Bottom <= 0m && _scale.Top >= 0m)
        {
            context.DrawLine(new Pen(_textBrush, 1), new Point(Area.Left, Y(0m)), new Point(Area.Right, Y(0m)));
        }

        context.DrawText(Text(title), new Point(0, 0));

        foreach (var tick in _scale.Ticks)
        {
            var label = Text(UiText.AxisIsk(tick));
            context.DrawText(label, new Point(Area.Left - GutterGap - label.Width, Y(tick) - label.Height / 2));
        }
    }

    /// <summary>
    /// Time labels centred under their position, kept inside the card, and the axis title centred below them.
    /// The first and the last label always show; labels in between only where they leave room to both sides.
    /// </summary>
    public void DrawTimeAxis(DrawingContext context, IReadOnlyList<(double X, string Label)> ticks, string title)
    {
        var top = Area.Bottom + 10;
        var placed = Place(ticks.Select(tick => (tick.X, Text(tick.Label))).ToList());

        foreach (var (left, text) in placed)
        {
            context.DrawText(text, new Point(left, top));
        }

        var caption = Text(title);
        context.DrawText(caption, new Point(Area.Left + (Area.Width - caption.Width) / 2, top + LabelSpace - 4));
    }

    /// <summary>The figure of one point, above or below it and kept inside the plot.</summary>
    public void DrawPointLabel(DrawingContext context, Point point, string label, IBrush? brush, bool isAbove)
    {
        var text = new FormattedText(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, weight: FontWeight.SemiBold), FontSize + 1, brush);
        var left = Math.Clamp(point.X - text.Width / 2, Area.Left, Math.Max(Area.Left, Area.Right - text.Width));

        context.DrawText(text, new Point(left, isAbove ? point.Y - text.Height - 8 : point.Y + 8));
    }

    /// <summary>The left edge of a column slot and the width of one slot.</summary>
    public (double Left, double Width) Slot(TimeAxis time, DateTime start)
    {
        var width = Area.Width / time.Count;

        return (Area.Left + width * time.IndexOf(start), width);
    }

    /// <summary>Labels for evenly spaced slots, centred under them, with the last slot always labelled.</summary>
    public IReadOnlyList<(double X, string Label)> SlotLabels(TimeAxis time)
    {
        var width = Area.Width / time.Count;
        var room = TimeLabelRoom(time.Label(time.Count - 1));
        var step = Math.Max(1, (int)Math.Ceiling((time.Count - 1) / (double)(room - 1)));
        var indices = Enumerable.Range(0, time.Count).Where(index => index % step == 0 || index == time.Count - 1);

        return indices.Select(index => (Area.Left + width * (index + 0.5), time.Label(index))).ToList();
    }

    /// <summary>How many evenly spread time labels fit, at least two.</summary>
    public int TimeLabelRoom(string widestLabel)
    {
        return Math.Max(2, (int)(Area.Width / (Text(widestLabel).Width + LabelGap)));
    }

    private List<(double Left, FormattedText Text)> Place(List<(double X, FormattedText Text)> ticks)
    {
        var placed = new List<(double Left, FormattedText Text)>();

        for (var index = 0; index < ticks.Count; index++)
        {
            var (x, text) = ticks[index];
            var left = Math.Clamp(x - text.Width / 2, 0, Math.Max(0, _bounds.Width - text.Width));
            var isLast = index == ticks.Count - 1;

            // The last label wins over the one before it when both do not fit.
            while (isLast && placed.Count > 1 && placed[^1].Left + placed[^1].Text.Width + LabelGap > left)
            {
                placed.RemoveAt(placed.Count - 1);
            }

            if (placed.Count == 0 || placed[^1].Left + placed[^1].Text.Width + LabelGap <= left)
            {
                placed.Add((left, text));
            }
        }

        return placed;
    }

    private FormattedText Text(string text)
    {
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, FontSize, _textBrush);
    }
}
