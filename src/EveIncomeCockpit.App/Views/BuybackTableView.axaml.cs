using Avalonia;
using Avalonia.Controls;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Buyback contracts; paging and column widths come from <see cref="PagedGridLayout"/>.
/// </summary>
public sealed partial class BuybackTableView : UserControl
{
    // The title and the card header with its notes sit above the table.
    private const double SpaceAroundTable = 480;

    private readonly PagedGridLayout _layout;

    public BuybackTableView()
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
