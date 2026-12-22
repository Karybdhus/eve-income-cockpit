using System.Windows.Input;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// Trading by hour, day or week with its costs in the open: above the zero line what the goods earned over their price
/// paid, below it the sales tax, the broker fees and the listing fees of units not traded yet stacked, and a bar across
/// each column at the profit that is left. So a slot with a good margin but heavy fees shows why its profit is small.
/// A click on a column chooses it.
/// </summary>
public sealed class TradingCourseChart : Control
{
    private static readonly Cursor Hand = new(StandardCursorType.Hand);

    public static readonly StyledProperty<IReadOnlyList<TradeSlot>?> SlotsProperty =
        AvaloniaProperty.Register<TradingCourseChart, IReadOnlyList<TradeSlot>?>(nameof(Slots));

    public static readonly StyledProperty<BucketSize> SizeProperty =
        AvaloniaProperty.Register<TradingCourseChart, BucketSize>(nameof(Size), BucketSize.Day);

    public static readonly StyledProperty<IBrush?> MarginBrushProperty =
        AvaloniaProperty.Register<TradingCourseChart, IBrush?>(nameof(MarginBrush));

    public static readonly StyledProperty<IBrush?> CostBrushProperty =
        AvaloniaProperty.Register<TradingCourseChart, IBrush?>(nameof(CostBrush));

    public static readonly StyledProperty<IBrush?> NetBrushProperty =
        AvaloniaProperty.Register<TradingCourseChart, IBrush?>(nameof(NetBrush));

    public static readonly StyledProperty<IBrush?> MutedBrushProperty =
        AvaloniaProperty.Register<TradingCourseChart, IBrush?>(nameof(MutedBrush));

    public static readonly StyledProperty<IBrush?> GridBrushProperty =
        AvaloniaProperty.Register<TradingCourseChart, IBrush?>(nameof(GridBrush));

    public static readonly StyledProperty<IBrush?> OpenListingBrushProperty =
        AvaloniaProperty.Register<TradingCourseChart, IBrush?>(nameof(OpenListingBrush));

    public static readonly StyledProperty<DateTime?> SelectedProperty =
        AvaloniaProperty.Register<TradingCourseChart, DateTime?>(nameof(Selected));

    public static readonly StyledProperty<ICommand?> SelectCommandProperty =
        AvaloniaProperty.Register<TradingCourseChart, ICommand?>(nameof(SelectCommand));

    static TradingCourseChart()
    {
        AffectsRender<TradingCourseChart>(SlotsProperty, SizeProperty, MarginBrushProperty, CostBrushProperty, NetBrushProperty, MutedBrushProperty, GridBrushProperty, OpenListingBrushProperty, SelectedProperty);
    }

    public IReadOnlyList<TradeSlot>? Slots
    {
        get => GetValue(SlotsProperty);
        set => SetValue(SlotsProperty, value);
    }

    public BucketSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public IBrush? MarginBrush
    {
        get => GetValue(MarginBrushProperty);
        set => SetValue(MarginBrushProperty, value);
    }

    /// <summary>Sales tax in full, broker fees in a lighter shade of it.</summary>
    public IBrush? CostBrush
    {
        get => GetValue(CostBrushProperty);
        set => SetValue(CostBrushProperty, value);
    }

    public IBrush? NetBrush
    {
        get => GetValue(NetBrushProperty);
        set => SetValue(NetBrushProperty, value);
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

    /// <summary>Listing fees of units not traded yet.</summary>
    public IBrush? OpenListingBrush
    {
        get => GetValue(OpenListingBrushProperty);
        set => SetValue(OpenListingBrushProperty, value);
    }

    /// <summary>The start of the chosen column, marked behind its bars.</summary>
    public DateTime? Selected
    {
        get => GetValue(SelectedProperty);
        set => SetValue(SelectedProperty, value);
    }

    /// <summary>Gets the start of the column the user clicked.</summary>
    public ICommand? SelectCommand
    {
        get => GetValue(SelectCommandProperty);
        set => SetValue(SelectCommandProperty, value);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        base.OnPointerPressed(e);

        if (SlotAt(e.GetPosition(this)) is { } slot && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            SelectCommand?.Execute(slot.Start);
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        base.OnPointerMoved(e);
        Cursor = SlotAt(e.GetPosition(this)) is null ? Cursor.Default : Hand;
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var slots = Slots ?? [];

        if (slots.Count == 0 || !ChartAxes.Fits(Bounds))
        {
            return;
        }

        var time = TimeOf(slots);
        var axes = AxesOf(slots);

        // Only painted areas take clicks, so the plot gets a transparent ground.
        context.FillRectangle(Brushes.Transparent, axes.Area);
        axes.DrawGrid(context);

        if (Selected is { } chosen && slots.Any(slot => slot.Start == chosen))
        {
            var (left, width) = axes.Slot(time, chosen);
            context.FillRectangle(GridBrush!, new Rect(left, axes.Area.Top, width, axes.Area.Height));
        }

        foreach (var slot in slots)
        {
            var (left, width) = axes.Slot(time, slot.Start);
            DrawSlot(context, slot, left + width * 0.15, width * 0.7, axes.Y);
        }

        axes.DrawValueAxis(context, UiText.ChartValueTitle(Size));
        axes.DrawTimeAxis(context, axes.SlotLabels(time), time.Title);
    }

    private TimeAxis TimeOf(IReadOnlyList<TradeSlot> slots)
    {
        return new TimeAxis(slots[0].Start, slots[^1].Start, Size);
    }

    private ChartAxes AxesOf(IReadOnlyList<TradeSlot> slots)
    {
        var top = slots.Max(slot => Math.Max(slot.Margin, slot.Net));
        var bottom = slots.Min(slot => Math.Min(Math.Min(slot.Margin, 0m) + slot.SalesTax + slot.BrokerFees + slot.OpenListingFees, slot.Net));

        return new ChartAxes(Bounds.Size, ValueScale.Around(bottom, top), MutedBrush, GridBrush);
    }

    private TradeSlot? SlotAt(Point point)
    {
        var slots = Slots ?? [];

        if (slots.Count == 0 || !ChartAxes.Fits(Bounds))
        {
            return null;
        }

        var time = TimeOf(slots);
        var axes = AxesOf(slots);

        return slots.FirstOrDefault(slot =>
        {
            var (left, width) = axes.Slot(time, slot.Start);

            return new Rect(left, axes.Area.Top, width, axes.Area.Height).Contains(point);
        });
    }

    private void DrawSlot(DrawingContext context, TradeSlot slot, double left, double width, Func<decimal, double> y)
    {
        var costBase = Math.Min(slot.Margin, 0m);
        var feeBase = costBase + slot.SalesTax;
        var openBase = feeBase + slot.BrokerFees;

        context.FillRectangle(Lighter(MarginBrush), ChartShapes.Column(left, width, y(0m), y(slot.Margin)));
        context.FillRectangle(CostBrush!, ChartShapes.Column(left, width, y(costBase), y(feeBase)));
        context.FillRectangle(Lighter(CostBrush), ChartShapes.Column(left, width, y(feeBase), y(openBase)));
        context.FillRectangle(Lighter(OpenListingBrush), ChartShapes.Column(left, width, y(openBase), y(openBase + slot.OpenListingFees)));

        var net = y(slot.Net);
        context.DrawLine(new Pen(NetBrush, 3), new Point(left - width * 0.1, net), new Point(left + width * 1.1, net));
    }

    private static IBrush Lighter(IBrush? brush)
    {
        return brush is ISolidColorBrush solid ? new SolidColorBrush(solid.Color, 0.5) : brush!;
    }
}
