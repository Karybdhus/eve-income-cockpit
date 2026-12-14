using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Ratting;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// Ratting by hour, day or week: one column per slot, stacked from the bottom as bounties after tax, ESS, loot and
/// escalation sales. A slot whose bounty tax outweighs its income reaches below the zero line. Slots without income
/// stay empty. Scales with its card inside the shared axes (<see cref="ChartAxes"/>).
/// </summary>
public sealed class RattingCourseChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<RattingSlot>?> SlotsProperty =
        AvaloniaProperty.Register<RattingCourseChart, IReadOnlyList<RattingSlot>?>(nameof(Slots));

    public static readonly StyledProperty<BucketSize> SizeProperty =
        AvaloniaProperty.Register<RattingCourseChart, BucketSize>(nameof(Size), BucketSize.Day);

    public static readonly StyledProperty<IBrush?> MutedBrushProperty =
        AvaloniaProperty.Register<RattingCourseChart, IBrush?>(nameof(MutedBrush));

    public static readonly StyledProperty<IBrush?> GridBrushProperty =
        AvaloniaProperty.Register<RattingCourseChart, IBrush?>(nameof(GridBrush));

    static RattingCourseChart()
    {
        AffectsRender<RattingCourseChart>(SlotsProperty, SizeProperty, MutedBrushProperty, GridBrushProperty);
    }

    public IReadOnlyList<RattingSlot>? Slots
    {
        get => GetValue(SlotsProperty);
        set => SetValue(SlotsProperty, value);
    }

    public BucketSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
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

        var slots = Slots ?? [];

        if (slots.Count == 0 || !ChartAxes.Fits(Bounds))
        {
            return;
        }

        var time = new TimeAxis(slots[0].Start, slots[^1].Start, Size);
        var top = slots.Max(slot => Math.Max(slot.Bounties, 0m) + slot.Ess + slot.Loot + slot.Escalations);
        var axes = new ChartAxes(Bounds.Size, ValueScale.Around(slots.Min(slot => slot.Bounties), top), MutedBrush, GridBrush);
        axes.DrawGrid(context);

        foreach (var slot in slots)
        {
            var (left, width) = axes.Slot(time, slot.Start);
            DrawSlot(context, slot, left + width * 0.15, width * 0.7, axes.Y);
        }

        axes.DrawValueAxis(context, UiText.ChartValueTitle(Size));
        axes.DrawTimeAxis(context, axes.SlotLabels(time), time.Title);
    }

    // Bounties sit on the zero line (or hang below it), ESS, loot and escalations stack on top of the positive part.
    private static void DrawSlot(DrawingContext context, RattingSlot slot, double left, double width, Func<decimal, double> y)
    {
        var stackBase = Math.Max(slot.Bounties, 0m);
        var lootBase = stackBase + slot.Ess;
        var escalationBase = lootBase + slot.Loot;

        context.FillRectangle(RattingColors.Bounties, ChartShapes.Column(left, width, y(0m), y(slot.Bounties)));
        context.FillRectangle(RattingColors.Ess, ChartShapes.Column(left, width, y(stackBase), y(lootBase)));
        context.FillRectangle(RattingColors.Loot, ChartShapes.Column(left, width, y(lootBase), y(escalationBase)));
        context.FillRectangle(RattingColors.Escalations, ChartShapes.Column(left, width, y(escalationBase), y(escalationBase + slot.Escalations)));
    }
}
