using Avalonia;
using Avalonia.Controls;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Places a list card and its detail card side by side, or the detail below the list once the list would get
/// narrower than its columns need; a table then never loses a column on a small window. Each card keeps
/// its own height, so a long detail never stretches the list.
/// </summary>
public sealed class DetailSplitPanel : Panel
{
    public static readonly StyledProperty<double> MainMinWidthProperty =
        AvaloniaProperty.Register<DetailSplitPanel, double>(nameof(MainMinWidth), 880);

    public static readonly StyledProperty<double> MainShareProperty =
        AvaloniaProperty.Register<DetailSplitPanel, double>(nameof(MainShare), 5.0 / 7.0);

    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<DetailSplitPanel, double>(nameof(Spacing), 16);

    static DetailSplitPanel()
    {
        AffectsMeasure<DetailSplitPanel>(MainMinWidthProperty, MainShareProperty, SpacingProperty);
    }

    public double MainMinWidth
    {
        get => GetValue(MainMinWidthProperty);
        set => SetValue(MainMinWidthProperty, value);
    }

    /// <summary>The list's share of the width while both cards stand side by side.</summary>
    public double MainShare
    {
        get => GetValue(MainShareProperty);
        set => SetValue(MainShareProperty, value);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? MainMinWidth : availableSize.Width;
        var (main, detail) = Widths(width);
        var heights = Children.Take(2).Select((child, index) => Measured(child, index == 0 ? main : detail)).ToList();

        if (heights.Count < 2)
        {
            return new Size(width, heights.FirstOrDefault());
        }

        return IsStacked(width)
            ? new Size(width, heights[0] + Spacing + heights[1])
            : new Size(width, Math.Max(heights[0], heights[1]));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (main, detail) = Widths(finalSize.Width);

        if (Children.Count > 0)
        {
            Children[0].Arrange(new Rect(0, 0, main, Children[0].DesiredSize.Height));
        }

        if (Children.Count > 1)
        {
            var detailRect = IsStacked(finalSize.Width)
                ? new Rect(0, Children[0].DesiredSize.Height + Spacing, detail, Children[1].DesiredSize.Height)
                : new Rect(main + Spacing, 0, detail, Children[1].DesiredSize.Height);
            Children[1].Arrange(detailRect);
        }

        return finalSize;
    }

    private static double Measured(Control child, double width)
    {
        child.Measure(new Size(width, double.PositiveInfinity));

        return child.DesiredSize.Height;
    }

    private bool IsStacked(double width)
    {
        return (width - Spacing) * MainShare < MainMinWidth;
    }

    private (double Main, double Detail) Widths(double width)
    {
        if (IsStacked(width))
        {
            return (width, width);
        }

        var main = (width - Spacing) * MainShare;

        return (main, width - Spacing - main);
    }
}
