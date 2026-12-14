using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace EveIncomeCockpit.App.Charts;

/// <summary>The small sample in front of a legend entry, drawn the way the charts draw the series.</summary>
internal sealed class LegendSample : Control
{
    public static readonly StyledProperty<IBrush?> BrushProperty =
        AvaloniaProperty.Register<LegendSample, IBrush?>(nameof(Brush));

    public static readonly StyledProperty<LegendMark> MarkProperty =
        AvaloniaProperty.Register<LegendSample, LegendMark>(nameof(Mark));

    static LegendSample()
    {
        AffectsRender<LegendSample>(BrushProperty, MarkProperty);
    }

    public LegendSample()
    {
        Width = 18;
        Height = 12;
        VerticalAlignment = VerticalAlignment.Center;
    }

    public IBrush? Brush
    {
        get => GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    public LegendMark Mark
    {
        get => GetValue(MarkProperty);
        set => SetValue(MarkProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var box = new Rect(Bounds.Size);
        var middle = box.Height / 2;

        switch (Mark)
        {
            case LegendMark.LightFill:
                context.FillRectangle(Faded(0.5), box);
                break;
            case LegendMark.Band:
                context.FillRectangle(Faded(0.25), box);
                break;
            case LegendMark.Bar:
                context.DrawLine(new Pen(Brush, 3), new Point(0, middle), new Point(box.Width, middle));
                break;
            case LegendMark.Line:
                context.DrawLine(new Pen(Brush, 2), new Point(0, middle), new Point(box.Width, middle));
                context.DrawEllipse(Brush, null, new Point(box.Width / 2, middle), 2.5, 2.5);
                break;
            case LegendMark.DashedLine:
                context.DrawLine(new Pen(Brush, 1.5) { DashStyle = new DashStyle([2, 2], 0) }, new Point(0, middle), new Point(box.Width, middle));
                break;
            case LegendMark.DashedBox:
                context.DrawRectangle(null, new Pen(Brush, 1) { DashStyle = new DashStyle([2, 2], 0) }, box.Deflate(0.5));
                break;
            case LegendMark.Hatched:
                DrawHatched(context, box);
                break;
            default:
                context.FillRectangle(Brush ?? Brushes.Gray, box, 2);
                break;
        }
    }

    // The same stripes and outline as the unknown markers of the income legend.
    private void DrawHatched(DrawingContext context, Rect box)
    {
        var pen = new Pen(Brush, 1);

        using (context.PushClip(box))
        {
            for (var x = -box.Height; x < box.Width; x += 4)
            {
                context.DrawLine(pen, new Point(x, box.Height), new Point(x + box.Height, 0));
            }
        }

        context.DrawRectangle(null, pen, box.Deflate(0.5));
    }

    private IBrush Faded(double opacity)
    {
        return Brush is ISolidColorBrush solid ? new SolidColorBrush(solid.Color, opacity) : Brush ?? Brushes.Gray;
    }
}
