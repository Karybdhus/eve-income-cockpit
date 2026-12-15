using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// One value per hour, day or week as a column; negative values reach below the zero line. Columns without data stay
/// empty. Scales with its card inside the shared axes (<see cref="ChartAxes"/>).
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

    public static readonly StyledProperty<IBrush?> GridBrushProperty =
        AvaloniaProperty.Register<ColumnsChart, IBrush?>(nameof(GridBrush));

    public static readonly StyledProperty<string?> ValueTitleProperty =
        AvaloniaProperty.Register<ColumnsChart, string?>(nameof(ValueTitle));

    static ColumnsChart()
    {
        AffectsRender<ColumnsChart>(ColumnsProperty, SizeProperty, ValueBrushProperty, LossBrushProperty, MutedBrushProperty, GridBrushProperty, ValueTitleProperty);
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

    public IBrush? GridBrush
    {
        get => GetValue(GridBrushProperty);
        set => SetValue(GridBrushProperty, value);
    }

    /// <summary>The unit above the value axis; ISK per hour, day or week when not set.</summary>
    public string? ValueTitle
    {
        get => GetValue(ValueTitleProperty);
        set => SetValue(ValueTitleProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var columns = Columns ?? [];

        if (columns.Count == 0 || !ChartAxes.Fits(Bounds))
        {
            return;
        }

        var time = new TimeAxis(columns[0].Start, columns[^1].Start, Size);
        var scale = ValueScale.Around(columns.Min(column => column.Value), columns.Max(column => column.Value));
        var axes = new ChartAxes(Bounds.Size, scale, MutedBrush, GridBrush);
        axes.DrawGrid(context);

        foreach (var column in columns)
        {
            var (left, width) = axes.Slot(time, column.Start);
            var brush = (column.Value < 0m ? LossBrush : ValueBrush)!;
            context.FillRectangle(brush, ChartShapes.Column(left + width * 0.15, width * 0.7, axes.Y(0m), axes.Y(column.Value)));
        }

        axes.DrawValueAxis(context, ValueTitle ?? UiText.ChartValueTitle(Size));
        axes.DrawTimeAxis(context, axes.SlotLabels(time), time.Title);
    }
}
