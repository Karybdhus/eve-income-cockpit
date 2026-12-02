using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// A donut chart of positive shares. The centre stays free for the total; a thin gap in the surface colour
/// separates neighbouring slices. Without slices an empty ring is drawn instead of a full circle.
/// </summary>
public sealed class PieChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<PieSlice>?> SlicesProperty =
        AvaloniaProperty.Register<PieChart, IReadOnlyList<PieSlice>?>(nameof(Slices));

    public static readonly StyledProperty<IBrush?> GapBrushProperty =
        AvaloniaProperty.Register<PieChart, IBrush?>(nameof(GapBrush));

    public static readonly StyledProperty<IBrush?> EmptyBrushProperty =
        AvaloniaProperty.Register<PieChart, IBrush?>(nameof(EmptyBrush));

    private const double RingShare = 0.28;

    static PieChart()
    {
        AffectsRender<PieChart>(SlicesProperty, GapBrushProperty, EmptyBrushProperty);
    }

    public IReadOnlyList<PieSlice>? Slices
    {
        get => GetValue(SlicesProperty);
        set => SetValue(SlicesProperty, value);
    }

    public IBrush? GapBrush
    {
        get => GetValue(GapBrushProperty);
        set => SetValue(GapBrushProperty, value);
    }

    public IBrush? EmptyBrush
    {
        get => GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var radius = Math.Min(Bounds.Width, Bounds.Height) / 2;
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var thickness = radius * RingShare;
        var slices = Slices?.Where(slice => slice.Value > 0).ToList() ?? [];
        var total = slices.Sum(slice => slice.Value);

        if (total <= 0 || radius <= 0)
        {
            context.DrawEllipse(null, new Pen(EmptyBrush, thickness), center, radius - thickness / 2, radius - thickness / 2);
            return;
        }

        DrawSlices(context, center, radius - thickness / 2, thickness, slices, total);
    }

    private void DrawSlices(DrawingContext context, Point center, double radius, double thickness, List<PieSlice> slices, double total)
    {
        var start = -Math.PI / 2;

        foreach (var slice in slices)
        {
            var sweep = 2 * Math.PI * slice.Value / total;
            var pen = new Pen(slice.Brush, thickness);

            if (slices.Count == 1)
            {
                context.DrawEllipse(null, pen, center, radius, radius);
                return;
            }

            context.DrawGeometry(null, pen, Arc(center, radius, start, sweep));
            DrawGap(context, center, radius, thickness, start);
            start += sweep;
        }
    }

    private void DrawGap(DrawingContext context, Point center, double radius, double thickness, double angle)
    {
        var inner = PointOn(center, radius - thickness / 2, angle);
        var outer = PointOn(center, radius + thickness / 2, angle);
        context.DrawLine(new Pen(GapBrush, 2), inner, outer);
    }

    private static StreamGeometry Arc(Point center, double radius, double start, double sweep)
    {
        var geometry = new StreamGeometry();

        using var stream = geometry.Open();
        stream.BeginFigure(PointOn(center, radius, start), isFilled: false);
        stream.ArcTo(PointOn(center, radius, start + sweep), new Size(radius, radius), 0, sweep > Math.PI, SweepDirection.Clockwise);
        stream.EndFigure(isClosed: false);

        return geometry;
    }

    private static Point PointOn(Point center, double radius, double angle)
    {
        return new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
    }
}
