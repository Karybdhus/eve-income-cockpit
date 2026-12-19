using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// The income page: category tiles that filter the table, every payment of the period with its type and
/// evidence, and the "to review" list of unassigned money by journal type.
/// </summary>
public sealed partial class IncomePaymentsViewModel : PeriodReportPageViewModel<IncomeReportResult>
{
    private static readonly IBrush AllMarker = SeriesPalette.Grey;

    private List<PaymentRowViewModel> _allRows = [];
    private CategoryTileViewModel? _filter;

    [ObservableProperty]
    private IReadOnlyList<CategoryTileViewModel> _tiles = [];

    [ObservableProperty]
    private string _countText = "";

    [ObservableProperty]
    private bool _hasData;

    public IncomePaymentsViewModel(IncomeReport report, ColumnLayoutStore layout)
        : base(report)
    {
        Table = new PaymentTableViewModel("income.payments", showSource: true, paged: true, layout);
        Refresh();
    }

    public PaymentTableViewModel Table { get; }

    [RelayCommand]
    private void Filter(CategoryTileViewModel tile)
    {
        _filter = tile;
        ApplyFilter();
    }

    protected override void Apply(IncomeReportResult result)
    {
        _allRows = result.Entries.Select(entry => new PaymentRowViewModel(entry)).ToList();
        HasData = _allRows.Count > 0;
        Tiles = IncomeBreakdown.Tiles(result.Summary, AllMarker);
        _filter = Tiles.FirstOrDefault(tile => tile.Category == _filter?.Category) ?? Tiles[0];
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        foreach (var tile in Tiles)
        {
            tile.IsSelected = tile == _filter;
        }

        Table.SetRows(_filter?.Category is { } category ? _allRows.Where(row => row.Category == category).ToList() : _allRows);
        CountText = UiText.PaymentCount(Table.TotalCount);
    }
}
