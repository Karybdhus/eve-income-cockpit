using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// A table shown one page at a time; the page size follows the window height. Column widths are the
/// user's and are remembered under the table's key.
/// </summary>
public abstract partial class PagedRowsViewModel<TRow>(string tableKey, ColumnLayoutStore layout) : ObservableObject, IPagedTable
{
    private const int MinimumPageSize = 10;

    private IReadOnlyList<TRow> _all = [];
    private int _pageSize = 25;

    /// <summary>The rows of the page on screen. The collection stays the same, so the grid keeps its sort arrow.</summary>
    public ObservableCollection<TRow> Rows { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
    private int _page;

    [ObservableProperty]
    private string _pageText = "";

    private int PageCount => Math.Max(1, (int)Math.Ceiling(_all.Count / (double)_pageSize));

    public void SetRows(IReadOnlyList<TRow> rows)
    {
        _all = Sort?.Apply(rows) ?? rows;
        Page = 0;
        ShowPage();
    }

    public int ReservedRows => PageCount > 1 ? _pageSize : 0;

    public void FitRows(int rowsThatFit)
    {
        var size = Math.Max(MinimumPageSize, rowsThatFit);

        if (size == _pageSize)
        {
            return;
        }

        var firstVisible = Page * _pageSize;
        _pageSize = size;
        Page = Math.Min(firstVisible / size, PageCount - 1);
        ShowPage();
    }

    public TableSort? Sort { get; private set; }

    /// <summary>Sorts every row, keeps the order for later loads and starts again on the first page.</summary>
    public void SortBy(TableSort sort)
    {
        Sort = sort;
        _all = sort.Apply(_all);
        Page = 0;
        ShowPage();
    }

    public IReadOnlyList<double> SavedWidths()
    {
        return layout.Widths(tableKey);
    }

    public void SaveWidths(IEnumerable<double> widths)
    {
        layout.SaveWidths(tableKey, widths);
    }

    [RelayCommand(CanExecute = nameof(HasPrevious))]
    private void PreviousPage()
    {
        Page--;
        ShowPage();
    }

    [RelayCommand(CanExecute = nameof(HasNext))]
    private void NextPage()
    {
        Page++;
        ShowPage();
    }

    private bool HasPrevious()
    {
        return Page > 0;
    }

    private bool HasNext()
    {
        return Page < PageCount - 1;
    }

    private void ShowPage()
    {
        Rows.Clear();

        foreach (var row in _all.Skip(Page * _pageSize).Take(_pageSize))
        {
            Rows.Add(row);
        }

        PageText = UiText.PageOf(Page + 1, PageCount);
        NextPageCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ReservedRows));
    }
}
