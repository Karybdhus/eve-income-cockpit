using Avalonia;
using Avalonia.Controls;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Lays cards out in as many equal columns as fit, so the last card of every row ends on the page's right edge.
/// Cards in one row share the tallest card's height; rows and columns keep the same gap.
/// </summary>
public sealed class CardWrapPanel : Panel
{
    public static readonly StyledProperty<double> MinCardWidthProperty =
        AvaloniaProperty.Register<CardWrapPanel, double>(nameof(MinCardWidth), 360);

    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<CardWrapPanel, double>(nameof(Spacing), 16);

    public static readonly StyledProperty<int> MaxColumnsProperty =
        AvaloniaProperty.Register<CardWrapPanel, int>(nameof(MaxColumns), int.MaxValue);

    public static readonly StyledProperty<bool> FillsLastRowProperty =
        AvaloniaProperty.Register<CardWrapPanel, bool>(nameof(FillsLastRow));

    static CardWrapPanel()
    {
        AffectsMeasure<CardWrapPanel>(MinCardWidthProperty, SpacingProperty, MaxColumnsProperty, FillsLastRowProperty);
    }

    public double MinCardWidth
    {
        get => GetValue(MinCardWidthProperty);
        set => SetValue(MinCardWidthProperty, value);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>Keeps cards that belong together in one row, however wide the page is.</summary>
    public int MaxColumns
    {
        get => GetValue(MaxColumnsProperty);
        set => SetValue(MaxColumnsProperty, value);
    }

    /// <summary>Lets the cards of a shorter last row share the full width instead of leaving a hole beside them.</summary>
    public bool FillsLastRow
    {
        get => GetValue(FillsLastRowProperty);
        set => SetValue(FillsLastRowProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? MinCardWidth : availableSize.Width;
        var columns = ColumnCount(width);
        var height = 0d;

        foreach (var row in Rows(columns))
        {
            var rowHeight = 0d;
            var cardWidth = CardWidth(width, ColumnsOf(row, columns));

            foreach (var child in row)
            {
                child.Measure(new Size(cardWidth, double.PositiveInfinity));
                rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
            }

            height += rowHeight + Spacing;
        }

        return new Size(width, Math.Max(0, height - Spacing));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var columns = ColumnCount(finalSize.Width);
        var top = 0d;

        foreach (var row in Rows(columns))
        {
            var rowHeight = row.Max(child => child.DesiredSize.Height);
            var cardWidth = CardWidth(finalSize.Width, ColumnsOf(row, columns));

            for (var index = 0; index < row.Count; index++)
            {
                var left = DevicePixels.Floor(this, index * (cardWidth + Spacing));
                var right = DevicePixels.Floor(this, (index + 1) * (cardWidth + Spacing)) - Spacing;
                row[index].Arrange(new Rect(left, top, Math.Max(0, right - left), rowHeight));
            }

            top += rowHeight + Spacing;
        }

        return finalSize;
    }

    // Never more columns than cards: two characters share the full width instead of leaving a gap.
    private int ColumnCount(double width)
    {
        var visible = Children.Count(child => child.IsVisible);
        var fitting = (int)Math.Floor((width + Spacing) / (MinCardWidth + Spacing));

        return Math.Max(1, Math.Min(Math.Min(fitting, MaxColumns), Math.Max(visible, 1)));
    }

    private int ColumnsOf(List<Control> row, int columns)
    {
        return FillsLastRow ? row.Count : columns;
    }

    private double CardWidth(double width, int columns)
    {
        return Math.Max(0, (width - (Spacing * (columns - 1))) / columns);
    }

    private IEnumerable<List<Control>> Rows(int columns)
    {
        return Children.Where(child => child.IsVisible).Chunk(columns).Select(chunk => chunk.ToList());
    }
}
