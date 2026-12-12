using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// One value per hour, day or week as a column; negative values reach below the zero line. Columns without data stay
/// empty. Scales with its card; the top value and both ends are labelled.
/// </summary>
public sealed class ColumnsChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<ChartColumn>?> ColumnsProperty =
        AvaloniaProperty.Register<ColumnsChart, IReadOnlyList<ChartColumn>?>(nameof(Columns));

    public static readonly StyledProperty<BucketSize> SizeProperty =
        AvaloniaProperty.Register<ColumnsChart, BucketSize>(nameof(Size), BucketSize.Day);

    public static readonly StyledProperty<IBrush?> ValueBrushProperty =
        AvaloniaProperty.Register<ColumnsChart, IBrush?>(nameof(ValueBrush));

    public static readonly StyledProperty<IBrush?> LossBrushProperty =
        AvaloniaProperty.Register<ColumnsChart, IBrush?>(nameof(LossBrush));

    public static readonly StyledProperty<IBrush?> MutedBrushProperty =
        AvaloniaProperty.Register<ColumnsChart, IBrush?>(nameof(MutedBrush));

    private const double LabelSpace = 22;
    private const double FontSize = 12;

    static ColumnsChart()
    {
        AffectsRender<ColumnsChart>(ColumnsProperty, SizeProperty, ValueBrushProperty, LossBrushProperty, MutedBrushProperty);
    }

    public IReadOnlyList<ChartColumn>? Columns
    {
        get => GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    public BucketSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public IBrush? ValueBrush
    {
        get => GetValue(ValueBrushProperty);
        set => SetValue(ValueBrushProperty, value);
    }

    public IBrush? LossBrush
    {
        get => GetValue(LossBrushProperty);
        set => SetValue(LossBrushProperty, value);
    }

    public IBrush? MutedBrush
    {
        get => GetValue(MutedBrushProperty);
        set => SetValue(MutedBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var columns = Columns ?? [];

        if (columns.Count == 0 || Bounds.Width <= 0 || Bounds.Height <= LabelSpace * 2)
        {
            return;
        }

        var axis = new TimeAxis(columns[0].Start, columns[^1].Start, Size);
        var top = Math.Max(1m, columns.Max(column => column.Value));
        var bottom = Math.Min(0m, columns.Min(column => column.Value));
        var area = new Rect(0, LabelSpace, Bounds.Width, Bounds.Height - LabelSpace * 2);
        double Y(decimal value) => area.Bottom - area.Height * (double)((value - bottom) / (top - bottom));
        var slot = area.Width / axis.Count;

        foreach (var column in columns)
        {
            var left = area.Left + slot * axis.IndexOf(column.Start) + slot * 0.15;
            var brush = (column.Value < 0m ? LossBrush : ValueBrush)!;
            context.FillRectangle(brush, ChartShapes.Column(left, slot * 0.7, Y(0m), Y(column.Value)));
        }

        context.DrawLine(new Pen(MutedBrush, 1), new Point(area.Left, Y(0m)), new Point(area.Right, Y(0m)));
        ChartShapes.DrawAxisLabels(context, Bounds, LabelSpace, Text(UiText.ShortIsk(top)), Text(axis.FirstLabel), Text(axis.LastLabel));
    }

    private FormattedText Text(string text)
    {
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, FontSize, MutedBrush);
    }
}
