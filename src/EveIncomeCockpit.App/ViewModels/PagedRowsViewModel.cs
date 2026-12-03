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

    [ObservableProperty]
    private IReadOnlyList<TRow> _rows = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
    private int _page;

    [ObservableProperty]
    private string _pageText = "";

    private int PageCount => Math.Max(1, (int)Math.Ceiling(_all.Count / (double)_pageSize));

    public void SetRows(IReadOnlyList<TRow> rows)
    {
        _all = rows;
        Page = 0;
        ShowPage();
    }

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
        Rows = _all.Skip(Page * _pageSize).Take(_pageSize).ToList();
        PageText = UiText.PageOf(Page + 1, PageCount);
        NextPageCommand.NotifyCanExecuteChanged();
    }
}
