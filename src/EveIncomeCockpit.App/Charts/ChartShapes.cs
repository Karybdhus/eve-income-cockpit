using Avalonia;
using Avalonia.Media;

namespace EveIncomeCockpit.App.Charts;

/// <summary>Drawing pieces the course charts share: a column between two heights and the labels around the plot.</summary>
internal static class ChartShapes
{
    public static Rect Column(double left, double width, double from, double to)
    {
        return new Rect(left, Math.Min(from, to), Math.Max(1, width), Math.Abs(from - to));
    }

    // The top value in the upper left, the first column's time in the lower left, the last one's in the lower right.
    public static void DrawAxisLabels(DrawingContext context, Rect bounds, double labelSpace, FormattedText top, FormattedText first, FormattedText last)
    {
        context.DrawText(top, new Point(0, 0));
        context.DrawText(first, new Point(0, bounds.Height - labelSpace + 4));
        context.DrawText(last, new Point(bounds.Width - last.Width, bounds.Height - labelSpace + 4));
    }
}
