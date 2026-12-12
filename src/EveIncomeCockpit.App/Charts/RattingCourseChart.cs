using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Ratting;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// Ratting by hour, day or week: one column per slot, stacked from the bottom as bounties after tax, ESS, loot and
/// escalation sales. A slot whose bounty tax outweighs its income reaches below the zero line. Slots without income
/// stay empty; the top value and both ends are labelled. Scales with its card.
/// </summary>
public sealed class RattingCourseChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<RattingSlot>?> SlotsProperty =
        AvaloniaProperty.Register<RattingCourseChart, IReadOnlyList<RattingSlot>?>(nameof(Slots));

    public static readonly StyledProperty<BucketSize> SizeProperty =
        AvaloniaProperty.Register<RattingCourseChart, BucketSize>(nameof(Size), BucketSize.Day);

    public static readonly StyledProperty<IBrush?> MutedBrushProperty =
        AvaloniaProperty.Register<RattingCourseChart, IBrush?>(nameof(MutedBrush));

    private const double LabelSpace = 22;
    private const double FontSize = 12;

    static RattingCourseChart()
    {
        AffectsRender<RattingCourseChart>(SlotsProperty, SizeProperty, MutedBrushProperty);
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

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var slots = Slots ?? [];

        if (slots.Count == 0 || Bounds.Width <= 0 || Bounds.Height <= LabelSpace * 2)
        {
            return;
        }

        var axis = new TimeAxis(slots[0].Start, slots[^1].Start, Size);
        var top = Math.Max(1m, slots.Max(slot => Math.Max(slot.Bounties, 0m) + slot.Ess + slot.Loot + slot.Escalations));
        var bottom = Math.Min(0m, slots.Min(slot => slot.Bounties));
        var area = new Rect(0, LabelSpace, Bounds.Width, Bounds.Height - LabelSpace * 2);
        double Y(decimal value) => area.Bottom - area.Height * (double)((value - bottom) / (top - bottom));
        var width = area.Width / axis.Count;

        foreach (var slot in slots)
        {
            DrawSlot(context, slot, area.Left + width * axis.IndexOf(slot.Start) + width * 0.15, width * 0.7, Y);
        }

        context.DrawLine(new Pen(MutedBrush, 1), new Point(area.Left, Y(0m)), new Point(area.Right, Y(0m)));
        ChartShapes.DrawAxisLabels(context, Bounds, LabelSpace, Text(UiText.ShortIsk(top)), Text(axis.FirstLabel), Text(axis.LastLabel));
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

    private FormattedText Text(string text)
    {
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, FontSize, MutedBrush);
    }
}
