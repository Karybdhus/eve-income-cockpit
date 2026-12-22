using Avalonia;
using Avalonia.Controls;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// A row of equally wide tiles that ends exactly on the page's right edge. A UniformGrid rounds every column up to
/// whole pixels, so at some widths the last tile reached past the page and lost its right border.
/// </summary>
public sealed class TilePanel : Panel
{
    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<TilePanel, int>(nameof(Columns), 4);

    static TilePanel()
    {
        AffectsMeasure<TilePanel>(ColumnsProperty);
    }

    public int Columns
    {
        get => GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width;
        var height = 0d;

        foreach (var row in Rows())
        {
            for (var index = 0; index < row.Length; index++)
            {
                row[index].Measure(new Size(Edge(width, index + 1) - Edge(width, index), double.PositiveInfinity));
            }

            height += row.Max(tile => tile.DesiredSize.Height);
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var top = 0d;

        foreach (var row in Rows())
        {
            var height = row.Max(tile => tile.DesiredSize.Height);

            for (var index = 0; index < row.Length; index++)
            {
                var left = Edge(finalSize.Width, index);
                row[index].Arrange(new Rect(left, top, Edge(finalSize.Width, index + 1) - left, height));
            }

            top += height;
        }

        return finalSize;
    }

    // Edges, not widths, sit on whole device pixels: neighbouring tiles then differ by at most one pixel.
    private double Edge(double width, int column)
    {
        return DevicePixels.Floor(this, width * column / Math.Max(1, Columns));
    }

    private IEnumerable<Control[]> Rows()
    {
        return Children.Where(child => child.IsVisible).Chunk(Math.Max(1, Columns));
    }
}
