using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// A thin bar from a shared middle line: to the right for more, to the left for less. The largest change of a list
/// fills one half (<see cref="Fraction"/> 1 or -1).
/// </summary>
public sealed class ChangeBar : Control
{
    private const double Thickness = 10;

    public static readonly StyledProperty<double> FractionProperty = AvaloniaProperty.Register<ChangeBar, double>(nameof(Fraction));
    public static readonly StyledProperty<IBrush?> BrushProperty = AvaloniaProperty.Register<ChangeBar, IBrush?>(nameof(Brush));
    public static readonly StyledProperty<IBrush?> AxisBrushProperty = AvaloniaProperty.Register<ChangeBar, IBrush?>(nameof(AxisBrush));

    static ChangeBar()
    {
        AffectsRender<ChangeBar>(FractionProperty, BrushProperty, AxisBrushProperty);
    }

    public double Fraction { get => GetValue(FractionProperty); set => SetValue(FractionProperty, value); }

    public IBrush? Brush { get => GetValue(BrushProperty); set => SetValue(BrushProperty, value); }

    public IBrush? AxisBrush { get => GetValue(AxisBrushProperty); set => SetValue(AxisBrushProperty, value); }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var middle = Math.Round(Bounds.Width / 2);
        var length = Math.Max(0, middle - 2) * Math.Min(1, Math.Abs(Fraction));
        context.FillRectangle(AxisBrush ?? Brushes.Gray, new Rect(middle, 0, 1, Bounds.Height));

        if (Fraction == 0)
        {
            return;
        }

        // A change too small for its scale still shows as a hairline, so it does not read as "nothing".
        var width = Math.Max(1, length);
        var left = Fraction > 0 ? middle + 1 : middle - width;
        context.DrawRectangle(Brush, null, new Rect(left, (Bounds.Height - Thickness) / 2, width, Thickness), 2, 2);
    }
}
