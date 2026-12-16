using System.ComponentModel;

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

using EveIncomeCockpit.App.ViewModels;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Shared behaviour of the table views: applies the saved column widths as shares of the card, saves them
/// after the user resized a column, tells the table how many rows fit into the window, keeps a short last page as tall
/// as a full one, sorts the whole table instead of only the page on screen when a header is clicked, keeps every head on one
/// line and puts the heads of figure columns (cell class "number") on the right, over their figures.
/// </summary>
internal sealed class PagedGridLayout
{
    // Approximate row height and the space the page header, tiles and pager take above and below the table.
    private const double RowHeight = 34;

    private readonly Control _owner;
    private readonly DataGrid _grid;
    private readonly double _spaceAroundTable;
    private TopLevel? _window;
    private INotifyPropertyChanged? _observed;

    public PagedGridLayout(Control owner, DataGrid grid, double spaceAroundTable)
    {
        _owner = owner;
        _grid = grid;
        _spaceAroundTable = spaceAroundTable;
        grid.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
        grid.Sorting += OnSorting;
        FormatHeads(grid);
    }

    private IPagedTable? Table => _owner.DataContext as IPagedTable;

    public void Attach()
    {
        _window = TopLevel.GetTopLevel(_owner);

        if (_window is not null)
        {
            _window.SizeChanged += OnWindowSizeChanged;
            FitRows();
        }
    }

    public void Detach()
    {
        if (_window is not null)
        {
            _window.SizeChanged -= OnWindowSizeChanged;
            _window = null;
        }
    }

    /// <summary>Called when the table changes: saved widths become shares, so the table never scrolls sideways.</summary>
    public void ApplyWidths()
    {
        Observe();
        FitRows();

        if (Table?.SavedWidths() is not { } widths || widths.Count != _grid.Columns.Count)
        {
            return;
        }

        for (var index = 0; index < widths.Count; index++)
        {
            _grid.Columns[index].Width = new DataGridLength(widths[index], DataGridLengthUnitType.Star);
        }
    }

    private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        FitRows();
    }

    private void FitRows()
    {
        if (Table is { } table && _window is not null)
        {
            table.FitRows((int)((_window.ClientSize.Height - _spaceAroundTable) / RowHeight));
        }

        ReserveRows();
    }

    private void Observe()
    {
        if (_observed is not null)
        {
            _observed.PropertyChanged -= OnTableChanged;
        }

        _observed = Table as INotifyPropertyChanged;

        if (_observed is not null)
        {
            _observed.PropertyChanged += OnTableChanged;
        }
    }

    private void OnTableChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IPagedTable.ReservedRows))
        {
            ReserveRows();
        }
    }

    // A short last page keeps the height of a full one (plus the header), so the pager and the cards beside it stay put.
    private void ReserveRows()
    {
        var rows = Table?.ReservedRows ?? 0;
        _grid.MinHeight = rows > 0 ? (rows + 1) * RowHeight : 0;
    }

    // The grid sorts and marks the page on screen, the table sorts every page the same way.
    private void OnSorting(object? sender, DataGridColumnEventArgs e)
    {
        if (Table is not { } table || MemberOf(e.Column) is not { } member)
        {
            return;
        }

        table.SortBy(new TableSort(member, table.Sort is { } current && current.Member == member && !current.Descending));
    }

    // Template columns name their sort property; bound text columns sort by the property they show.
    private static string? MemberOf(DataGridColumn column)
    {
        if (!string.IsNullOrEmpty(column.SortMemberPath))
        {
            return column.SortMemberPath;
        }

        var binding = (column as DataGridBoundColumn)?.Binding;

        return binding?.GetType().GetProperty("Path")?.GetValue(binding)?.ToString();
    }

    // Heads stay on one line: a narrow column cuts its head off with an ellipsis and shows it whole on hover. The cell
    // style right-aligns the figures; their heads go right too, a text head would stay on the left, away from them.
    private static void FormatHeads(DataGrid grid)
    {
        foreach (var column in grid.Columns)
        {
            if (column.Header is string text)
            {
                var isNumber = column.CellStyleClasses.Contains("number");
                var head = new TextBlock
                {
                    Text = text,
                    HorizontalAlignment = isNumber ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                    TextAlignment = isNumber ? TextAlignment.Right : TextAlignment.Left,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                };
                ToolTip.SetTip(head, text);
                column.Header = head;
            }
        }
    }

    // A resize ends with the pointer released on the header; saving then avoids writing on every frame.
    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        // A hidden column reports 0; a minimum keeps its stored width usable.
        Table?.SaveWidths(_grid.Columns.Select(column => Math.Max(column.ActualWidth, 40)));
    }
}
