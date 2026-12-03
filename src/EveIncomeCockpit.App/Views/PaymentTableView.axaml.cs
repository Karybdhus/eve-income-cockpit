using Avalonia;
using Avalonia.Controls;

using EveIncomeCockpit.App.ViewModels.Income;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// The payments table; paging and column widths come from <see cref="PagedGridLayout"/>.
/// </summary>
public sealed partial class PaymentTableView : UserControl
{
    private const int SourceColumn = 3;
    private const double SpaceAroundTable = 520;

    private readonly PagedGridLayout _layout;

    public PaymentTableView()
    {
        InitializeComponent();
        _layout = new PagedGridLayout(this, Grid, SpaceAroundTable);
        DataContextChanged += (_, _) => ApplyLayout();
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

    private void ApplyLayout()
    {
        if (DataContext is PaymentTableViewModel table)
        {
            Grid.Columns[SourceColumn].IsVisible = table.ShowSource;
            _layout.ApplyWidths();
        }
    }
}
