using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using EveIncomeCockpit.Core.Ratting;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// Ratting by day: one column per day, stacked from the bottom as bounties after tax, ESS and loot sales. A day whose
/// bounty tax outweighs its income reaches below the zero line. Days without income stay empty; the top value and both
/// ends are labelled. Scales with its card.
/// </summary>
public sealed class RattingDaysChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<RattingDay>?> DaysProperty =
        AvaloniaProperty.Register<RattingDaysChart, IReadOnlyList<RattingDay>?>(nameof(Days));

    public static readonly StyledProperty<IBrush?> MutedBrushProperty =
        AvaloniaProperty.Register<RattingDaysChart, IBrush?>(nameof(MutedBrush));

    private const double LabelSpace = 22;
    private const double FontSize = 12;

    static RattingDaysChart()
    {
        AffectsRender<RattingDaysChart>(DaysProperty, MutedBrushProperty);
    }

    public IReadOnlyList<RattingDay>? Days
    {
        get => GetValue(DaysProperty);
        set => SetValue(DaysProperty, value);
    }

    public IBrush? MutedBrush
    {
        get => GetValue(MutedBrushProperty);
        set => SetValue(MutedBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var days = Days ?? [];

        if (days.Count == 0 || Bounds.Width <= 0 || Bounds.Height <= LabelSpace * 2)
        {
            return;
        }

        var first = days[0].Day;
        var count = days[^1].Day.DayNumber - first.DayNumber + 1;
        var top = Math.Max(1m, days.Max(day => Math.Max(day.Bounties, 0m) + day.Ess + day.Loot + day.Escalations));
        var bottom = Math.Min(0m, days.Min(day => day.Bounties));
        var area = new Rect(0, LabelSpace, Bounds.Width, Bounds.Height - LabelSpace * 2);
        double Y(decimal value) => area.Bottom - area.Height * (double)((value - bottom) / (top - bottom));
        var slot = area.Width / count;

        foreach (var day in days)
        {
            var left = area.Left + slot * (day.Day.DayNumber - first.DayNumber) + slot * 0.15;
            DrawDay(context, day, left, slot * 0.7, Y);
        }

        context.DrawLine(new Pen(MutedBrush, 1), new Point(area.Left, Y(0m)), new Point(area.Right, Y(0m)));
        DrawLabels(context, top, first, days[^1].Day);
    }

    // Bounties sit on the zero line (or hang below it), ESS, loot and escalations stack on top of the positive part.
    private static void DrawDay(DrawingContext context, RattingDay day, double left, double width, Func<decimal, double> y)
    {
        var bounties = day.Bounties;
        var stackBase = Math.Max(bounties, 0m);

        context.FillRectangle(RattingColors.Bounties, Column(left, width, y(0m), y(bounties)));
        context.FillRectangle(RattingColors.Ess, Column(left, width, y(stackBase), y(stackBase + day.Ess)));
        context.FillRectangle(RattingColors.Loot, Column(left, width, y(stackBase + day.Ess), y(stackBase + day.Ess + day.Loot)));

        var escalationBase = stackBase + day.Ess + day.Loot;
        context.FillRectangle(RattingColors.Escalations, Column(left, width, y(escalationBase), y(escalationBase + day.Escalations)));
    }

    private static Rect Column(double left, double width, double from, double to)
    {
        return new Rect(left, Math.Min(from, to), Math.Max(1, width), Math.Abs(from - to));
    }

    private void DrawLabels(DrawingContext context, decimal top, DateOnly first, DateOnly last)
    {
        context.DrawText(Text(UiText.ShortIsk(top)), new Point(0, 0));
        context.DrawText(Text(UiText.Day(first)), new Point(0, Bounds.Height - LabelSpace + 4));

        var end = Text(UiText.Day(last));
        context.DrawText(end, new Point(Bounds.Width - end.Width, Bounds.Height - LabelSpace + 4));
    }

    private FormattedText Text(string text)
    {
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, FontSize, MutedBrush);
    }
}
