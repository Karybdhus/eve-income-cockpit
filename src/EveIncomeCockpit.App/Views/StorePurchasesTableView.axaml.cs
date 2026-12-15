using Avalonia;
using Avalonia.Controls;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// The detected LP store purchases; paging and column widths come from <see cref="PagedGridLayout"/>.
/// </summary>
public sealed partial class StorePurchasesTableView : UserControl
{
    // Tiles, the chart and the period bar sit above the table.
    private const double SpaceAroundTable = 560;

    private readonly PagedGridLayout _layout;

    public StorePurchasesTableView()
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
