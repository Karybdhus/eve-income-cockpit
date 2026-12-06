using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using EveIncomeCockpit.App.Trading;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// Trading by day: a muted revenue column with the profit column in front of it; losses reach below the zero
/// line. Days without sales stay empty. Scales with its card; the top value and both ends are labelled.
/// </summary>
public sealed class DailyColumnsChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<TradeDay>?> DaysProperty =
        AvaloniaProperty.Register<DailyColumnsChart, IReadOnlyList<TradeDay>?>(nameof(Days));

    public static readonly StyledProperty<IBrush?> ProfitBrushProperty =
        AvaloniaProperty.Register<DailyColumnsChart, IBrush?>(nameof(ProfitBrush));

    public static readonly StyledProperty<IBrush?> LossBrushProperty =
        AvaloniaProperty.Register<DailyColumnsChart, IBrush?>(nameof(LossBrush));

    public static readonly StyledProperty<IBrush?> MutedBrushProperty =
        AvaloniaProperty.Register<DailyColumnsChart, IBrush?>(nameof(MutedBrush));

    /// <summary>Off where the profit is the figure that matters: next to a much larger revenue it would shrink to a sliver.</summary>
    public static readonly StyledProperty<bool> ShowRevenueProperty =
        AvaloniaProperty.Register<DailyColumnsChart, bool>(nameof(ShowRevenue), defaultValue: true);

    private const double LabelSpace = 22;
    private const double FontSize = 12;

    static DailyColumnsChart()
    {
        AffectsRender<DailyColumnsChart>(DaysProperty, ProfitBrushProperty, LossBrushProperty, MutedBrushProperty, ShowRevenueProperty);
    }

    public IReadOnlyList<TradeDay>? Days
    {
        get => GetValue(DaysProperty);
        set => SetValue(DaysProperty, value);
    }

    public IBrush? ProfitBrush
    {
        get => GetValue(ProfitBrushProperty);
        set => SetValue(ProfitBrushProperty, value);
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

    public bool ShowRevenue
    {
        get => GetValue(ShowRevenueProperty);
        set => SetValue(ShowRevenueProperty, value);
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
        var showRevenue = ShowRevenue;
        var top = Math.Max(1m, days.Max(day => showRevenue ? Math.Max(day.Revenue, day.Profit) : day.Profit));
        var bottom = Math.Min(0m, days.Min(day => day.Profit));
        var area = new Rect(0, LabelSpace, Bounds.Width, Bounds.Height - LabelSpace * 2);
        double Y(decimal value) => area.Bottom - area.Height * (double)((value - bottom) / (top - bottom));
        var slot = area.Width / count;
        var revenueBrush = MutedBrush is ISolidColorBrush muted ? new SolidColorBrush(muted.Color, 0.35) : MutedBrush;

        foreach (var day in days)
        {
            var left = area.Left + slot * (day.Day.DayNumber - first.DayNumber) + slot * 0.15;
            var width = slot * 0.7;
            var profitBrush = (day.Profit < 0m ? LossBrush : ProfitBrush)!;

            if (showRevenue)
            {
                context.FillRectangle(revenueBrush!, Column(left, width, Y(0m), Y(day.Revenue)));
                context.FillRectangle(profitBrush, Column(left + width * 0.2, width * 0.6, Y(0m), Y(day.Profit)));
            }
            else
            {
                context.FillRectangle(profitBrush, Column(left, width, Y(0m), Y(day.Profit)));
            }
        }

        context.DrawLine(new Pen(MutedBrush, 1), new Point(area.Left, Y(0m)), new Point(area.Right, Y(0m)));
        DrawLabels(context, top, first, days[^1].Day);
    }

    private static Rect Column(double left, double width, double zero, double value)
    {
        return new Rect(left, Math.Min(zero, value), Math.Max(1, width), Math.Abs(zero - value));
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
