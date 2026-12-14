using Avalonia;

namespace EveIncomeCockpit.App.Charts;

/// <summary>Drawing pieces the course charts share: a column between two heights.</summary>
internal static class ChartShapes
{
    public static Rect Column(double left, double width, double from, double to)
    {
        return new Rect(left, Math.Min(from, to), Math.Max(1, width), Math.Abs(from - to));
    }
}
