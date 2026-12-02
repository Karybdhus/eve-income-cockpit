using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

using EveIncomeCockpit.App.ViewModels.Income;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Applies the saved column widths, saves them after the user resized a column, and tells a paged table
/// how many rows fit into the window, so only one screen of rows is built at a time.
/// </summary>
public sealed partial class PaymentTableView : UserControl
{
    private const int SourceColumn = 3;

    // Approximate row height and the space the page header, tiles and pager take above and below the table.
    private const double RowHeight = 34;
    private const double SpaceAroundTable = 520;

    private TopLevel? _window;

    public PaymentTableView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => ApplyLayout();
        Grid.AddHandler(PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this);

        if (_window is not null)
        {
            _window.SizeChanged += OnWindowSizeChanged;
            FitRows();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_window is not null)
        {
            _window.SizeChanged -= OnWindowSizeChanged;
            _window = null;
        }

        base.OnDetachedFromVisualTree(e);
    }

    private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        FitRows();
    }

    private void FitRows()
    {
        if (DataContext is PaymentTableViewModel table && _window is not null)
        {
            // The shell zooms the whole frame, so the usable height in layout units shrinks with the zoom.
            var zoom = this.FindAncestorOfType<LayoutTransformControl>()?.LayoutTransform is ScaleTransform scale ? scale.ScaleY : 1.0;
            table.FitRows((int)((_window.ClientSize.Height / zoom - SpaceAroundTable) / RowHeight));
        }
    }

    private void ApplyLayout()
    {
        if (DataContext is not PaymentTableViewModel table)
        {
            return;
        }

        Grid.Columns[SourceColumn].IsVisible = table.ShowSource;
        FitRows();
        var widths = table.SavedWidths();

        if (widths.Count != Grid.Columns.Count)
        {
            return;
        }

        for (var index = 0; index < widths.Count; index++)
        {
            // Saved widths become shares of the card, so the table always fits without sideways scrolling.
            Grid.Columns[index].Width = new DataGridLength(widths[index], DataGridLengthUnitType.Star);
        }
    }

    // A resize ends with the pointer released on the header; saving then avoids writing on every frame.
    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (DataContext is PaymentTableViewModel table)
        {
            // A hidden column reports 0; a minimum keeps its stored width usable.
            table.SaveWidths(Grid.Columns.Select(column => Math.Max(column.ActualWidth, 40)));
        }
    }
}
