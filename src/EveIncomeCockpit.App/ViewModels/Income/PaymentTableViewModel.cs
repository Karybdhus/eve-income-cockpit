using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// A payments table that shows one page at a time; the page size follows the window height, so only
/// as many rows are built as fit on the screen. The evidence column is only shown on detail pages;
/// column widths are the user's and are remembered per table.
/// </summary>
public sealed partial class PaymentTableViewModel(string tableKey, bool showSource, bool paged, ColumnLayoutStore layout)
    : ObservableObject, IPagedTable
{
    private const int MinimumPageSize = 10;

    private IReadOnlyList<PaymentRowViewModel> _all = [];
    private int _pageSize = 25;

    [ObservableProperty]
    private IReadOnlyList<PaymentRowViewModel> _rows = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
    private int _page;

    [ObservableProperty]
    private string _pageText = "";

    public bool ShowSource { get; } = showSource;

    public bool IsPaged { get; } = paged;

    public int TotalCount => _all.Count;

    private int PageCount => Math.Max(1, (int)Math.Ceiling(_all.Count / (double)_pageSize));

    /// <summary>New data: back to the first page.</summary>
    public void SetRows(IReadOnlyList<PaymentRowViewModel> rows)
    {
        _all = rows;
        Page = 0;
        ShowPage();
    }

    /// <summary>Called by the view when the window height changes.</summary>
    public void FitRows(int rowsThatFit)
    {
        var size = Math.Max(MinimumPageSize, rowsThatFit);

        if (!IsPaged || size == _pageSize)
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
        Rows = IsPaged ? _all.Skip(Page * _pageSize).Take(_pageSize).ToList() : _all;
        PageText = UiText.PageOf(Page + 1, PageCount);
        NextPageCommand.NotifyCanExecuteChanged();
    }
}
