using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// A thin bar split by origin: opening stock, bought, dropped, own production, and unexplained (hatched outline, never a solid
/// share). Widths follow the quantities.
/// </summary>
public sealed class OriginBar : Control
{
    public static readonly StyledProperty<double> OpeningProperty = AvaloniaProperty.Register<OriginBar, double>(nameof(Opening));
    public static readonly StyledProperty<double> BoughtProperty = AvaloniaProperty.Register<OriginBar, double>(nameof(Bought));
    public static readonly StyledProperty<double> DroppedProperty = AvaloniaProperty.Register<OriginBar, double>(nameof(Dropped));
    public static readonly StyledProperty<double> ProducedProperty = AvaloniaProperty.Register<OriginBar, double>(nameof(Produced));
    public static readonly StyledProperty<double> UnexplainedProperty = AvaloniaProperty.Register<OriginBar, double>(nameof(Unexplained));
    public static readonly StyledProperty<IBrush?> OpeningBrushProperty = AvaloniaProperty.Register<OriginBar, IBrush?>(nameof(OpeningBrush));
    public static readonly StyledProperty<IBrush?> BoughtBrushProperty = AvaloniaProperty.Register<OriginBar, IBrush?>(nameof(BoughtBrush));
    public static readonly StyledProperty<IBrush?> DroppedBrushProperty = AvaloniaProperty.Register<OriginBar, IBrush?>(nameof(DroppedBrush));
    public static readonly StyledProperty<IBrush?> ProducedBrushProperty = AvaloniaProperty.Register<OriginBar, IBrush?>(nameof(ProducedBrush));
    public static readonly StyledProperty<IBrush?> UnexplainedBrushProperty = AvaloniaProperty.Register<OriginBar, IBrush?>(nameof(UnexplainedBrush));

    static OriginBar()
    {
        AffectsRender<OriginBar>(OpeningProperty, BoughtProperty, DroppedProperty, ProducedProperty, UnexplainedProperty,
            OpeningBrushProperty, BoughtBrushProperty, DroppedBrushProperty, ProducedBrushProperty, UnexplainedBrushProperty);
    }

    public double Opening { get => GetValue(OpeningProperty); set => SetValue(OpeningProperty, value); }

    public double Bought { get => GetValue(BoughtProperty); set => SetValue(BoughtProperty, value); }

    public double Dropped { get => GetValue(DroppedProperty); set => SetValue(DroppedProperty, value); }

    public double Produced { get => GetValue(ProducedProperty); set => SetValue(ProducedProperty, value); }

    public double Unexplained { get => GetValue(UnexplainedProperty); set => SetValue(UnexplainedProperty, value); }

    public IBrush? OpeningBrush { get => GetValue(OpeningBrushProperty); set => SetValue(OpeningBrushProperty, value); }

    public IBrush? BoughtBrush { get => GetValue(BoughtBrushProperty); set => SetValue(BoughtBrushProperty, value); }

    public IBrush? DroppedBrush { get => GetValue(DroppedBrushProperty); set => SetValue(DroppedBrushProperty, value); }

    public IBrush? ProducedBrush { get => GetValue(ProducedBrushProperty); set => SetValue(ProducedBrushProperty, value); }

    public IBrush? UnexplainedBrush { get => GetValue(UnexplainedBrushProperty); set => SetValue(UnexplainedBrushProperty, value); }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var total = Opening + Bought + Dropped + Produced + Unexplained;

        if (total <= 0 || Bounds.Width <= 0)
        {
            return;
        }

        var height = Math.Min(10, Bounds.Height);
        var top = (Bounds.Height - height) / 2;
        var left = 0.0;

        foreach (var (share, brush) in new[] { (Opening, OpeningBrush), (Bought, BoughtBrush), (Dropped, DroppedBrush), (Produced, ProducedBrush) })
        {
            var width = Bounds.Width * share / total;
            context.FillRectangle(brush ?? Brushes.Gray, new Rect(left, top, width, height));
            left += width;
        }

        if (Unexplained > 0)
        {
            var dashed = new Pen(UnexplainedBrush, 1) { DashStyle = new DashStyle([2, 2], 0) };
            context.DrawRectangle(null, dashed, new Rect(left + 0.5, top + 0.5, Math.Max(1, Bounds.Width - left - 1), height - 1));
        }
    }
}
