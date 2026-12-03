using Avalonia;
using Avalonia.Controls;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// The asset table; paging and column widths come from <see cref="PagedGridLayout"/>.
/// </summary>
public sealed partial class AssetTableView : UserControl
{
    // Tiles, the two chart cards and the filter row sit above the table.
    private const double SpaceAroundTable = 900;

    private readonly PagedGridLayout _layout;

    public AssetTableView()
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
