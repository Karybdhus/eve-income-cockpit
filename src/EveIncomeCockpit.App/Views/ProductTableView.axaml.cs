using Avalonia;
using Avalonia.Controls;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Sold output per product; paging and column widths come from <see cref="PagedGridLayout"/>.
/// </summary>
public sealed partial class ProductTableView : UserControl
{
    // The title, the period bar, the tabs and the card header sit above the table.
    private const double SpaceAroundTable = 620;

    private readonly PagedGridLayout _layout;

    public ProductTableView()
    {
        InitializeComponent();
        _layout = new PagedGridLayout(this, Grid, SpaceAroundTable);
        DataContextChanged += (_, _) => _layout.ApplyWidths();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _layout.Attach();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _layout.Detach();
        base.OnDetachedFromVisualTree(e);
    }
}
