using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Provenance;

namespace EveIncomeCockpit.App.ViewModels.Provenance;

/// <summary>
/// Today's stock by item and origin, narrowed by search and an origin filter. It shows what is still there to
/// sell and where it came from.
/// </summary>
public sealed partial class StockSectionViewModel : ObservableObject
{
    private IReadOnlyList<StockRowViewModel> _allRows = [];

    [ObservableProperty]
    private string _search = "";

    [ObservableProperty]
    private OriginFilterOption _selectedFilter;

    public StockSectionViewModel(ColumnLayoutStore layout)
    {
        Table = new LotTableViewModel(layout);
        FilterOptions = OriginFilterOption.All;
        _selectedFilter = FilterOptions[0];
    }

    public LotTableViewModel Table { get; }

    public IReadOnlyList<OriginFilterOption> FilterOptions { get; }

    public void Show(IReadOnlyList<StockRow> stock)
    {
        ArgumentNullException.ThrowIfNull(stock);

        _allRows = stock.Select(row => new StockRowViewModel(row)).ToList();
        ApplyFilter();
    }

    partial void OnSearchChanged(string value)
    {
        ApplyFilter();
    }

    partial void OnSelectedFilterChanged(OriginFilterOption value)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var term = Search.Trim();

        Table.SetRows(_allRows
            .Where(row => SelectedFilter.Matches(row.Row))
            .Where(row => term.Length == 0 || row.Item.Contains(term, StringComparison.CurrentCultureIgnoreCase))
            .ToList());
    }
}
