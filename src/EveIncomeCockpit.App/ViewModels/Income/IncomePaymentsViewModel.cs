using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// The income page: every payment of the period with its type and evidence, mixed or split into money in and money
/// out, tiles that filter the table, and the sums that tie the views together.
/// </summary>
public sealed partial class IncomePaymentsViewModel : PeriodReportPageViewModel<IncomeReportResult>
{
    private const int DefaultTileColumns = 5;

    // Eight income tiles fill two rows of four.
    private const int IncomeTileColumns = 4;

    private static readonly IBrush AllMarker = SeriesPalette.Grey;

    private IncomeReportResult? _result;
    private CategoryTileViewModel? _filter;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMixed))]
    [NotifyPropertyChangedFor(nameof(IsIncome))]
    [NotifyPropertyChangedFor(nameof(IsExpenses))]
    [NotifyPropertyChangedFor(nameof(TileColumns))]
    private IncomeView _view;

    [ObservableProperty]
    private IReadOnlyList<CategoryTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _totals = [];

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

    public bool IsMixed => View == IncomeView.Mixed;

    public bool IsIncome => View == IncomeView.Income;

    public bool IsExpenses => View == IncomeView.Expenses;

    public int TileColumns => IsIncome ? IncomeTileColumns : DefaultTileColumns;

    [RelayCommand]
    private void ShowView(IncomeView view)
    {
        View = view;
        ShowTiles();
    }

    [RelayCommand]
    private void Filter(CategoryTileViewModel tile)
    {
        _filter = tile;
        ApplyFilter();
    }

    protected override void Apply(IncomeReportResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        _result = result;
        HasData = result.Entries.Count > 0;
        Totals = TotalsOf(result.CashFlow);
        ShowTiles();
    }

    // A new period keeps the chosen filter; a view that does not have it starts with everything.
    private void ShowTiles()
    {
        if (_result is null)
        {
            return;
        }

        Tiles = View switch
        {
            IncomeView.Income => CashFlowTiles.Income(_result),
            IncomeView.Expenses => CashFlowTiles.Expenses(_result),
            _ => IncomeBreakdown.Tiles(_result.Summary, AllMarker),
        };
        _filter = Tiles.FirstOrDefault(tile => tile.Category == _filter?.Category && tile.Group == _filter?.Group) ?? Tiles[0];
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        foreach (var tile in Tiles)
        {
            tile.IsSelected = tile == _filter;
        }

        Table.SetRows(_result?.Entries.Where(IsShown).Select(entry => new PaymentRowViewModel(entry, showFlow: !IsMixed)).ToList() ?? []);
        CountText = UiText.PaymentCount(Table.TotalCount);
    }

    private bool IsShown(ClassifiedEntry entry)
    {
        if (IsMixed)
        {
            return _filter?.Category is not { } category || entry.ListedCategory == category;
        }

        return _filter?.Group is { } group
            ? entry.FlowGroup == group
            : CashFlow.SideOf(entry.FlowGroup) == (IsIncome ? CashFlowSide.Income : CashFlowSide.Expense);
    }

    private static IReadOnlyList<KpiTileViewModel> TotalsOf(CashFlowSummary flow)
    {
        return
        [
            new KpiTileViewModel(UiText.Income, UiText.Isk(flow.Income), ""),
            new KpiTileViewModel(UiText.Expenses, UiText.Isk(flow.Expenses), ""),
            new KpiTileViewModel(UiText.CashFlowUnresolved, UiText.Isk(flow.Unresolved), ""),
            new KpiTileViewModel(UiText.CashFlowNeutral, UiText.Isk(flow.Neutral), ""),
            new KpiTileViewModel(UiText.CashFlowBalance, UiText.Isk(flow.Balance), ""),
        ];
    }
}
