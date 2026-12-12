using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.App.ViewModels.Contracts;

/// <summary>
/// The contract page: sales and courier income of the period with what is still open, contract running costs, the
/// list of contracts with filters and search, and the detail of the selected contract. All characters count as
/// one whole.
/// </summary>
public sealed partial class ContractsPageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    public PageLoader Loader { get; } = new();

    private readonly ContractReport _report;
    private IReadOnlyList<ContractRowViewModel> _allRows = [];

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private string _issues = "";

    [ObservableProperty]
    private bool _hasIssues;

    [ObservableProperty]
    private string _search = "";

    [ObservableProperty]
    private ContractFilterOption _selectedPurposeFilter;

    [ObservableProperty]
    private ContractFilterOption _selectedStatusFilter;

    [ObservableProperty]
    private ContractDetailViewModel? _detail;

    public ContractsPageViewModel(ContractReport report, ColumnLayoutStore layout)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        PurposeFilters = ContractFilterOption.Purposes;
        StatusFilters = ContractFilterOption.Statuses;
        _selectedPurposeFilter = PurposeFilters[0];
        _selectedStatusFilter = StatusFilters[0];
        Table = new ContractTableViewModel(layout);
        Table.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ContractTableViewModel.SelectedRow))
            {
                ShowDetail(Table.SelectedRow?.Row.ContractId);
            }
        };
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Load();
    }

    public PeriodSelectorViewModel Period { get; }

    public ContractTableViewModel Table { get; }

    public IReadOnlyList<ContractFilterOption> PurposeFilters { get; }

    public IReadOnlyList<ContractFilterOption> StatusFilters { get; }

    public bool HasDetail => Detail is not null;

    public void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        Load();
    }

    partial void OnSearchChanged(string value)
    {
        ApplyFilter();
    }

    partial void OnSelectedPurposeFilterChanged(ContractFilterOption value)
    {
        ApplyFilter();
    }

    partial void OnSelectedStatusFilterChanged(ContractFilterOption value)
    {
        ApplyFilter();
    }

    partial void OnDetailChanged(ContractDetailViewModel? value)
    {
        OnPropertyChanged(nameof(HasDetail));
    }

    private void Load()
    {
        var shownId = Table.SelectedRow?.Row.ContractId;
        var period = Period.Current();
        Loader.Run(() => _report.Load(period), result => Apply(result, shownId));
    }

    private void Apply(ContractReportResult result, long? shownId)
    {
        var totals = result.Totals;

        HasData = result.Rows.Count > 0;
        Tiles =
        [
            new(UiText.SalesPaid, UiText.PaidWithPending(totals.SalesPaid, totals.SalesPending), UiText.PaidWithPendingNote),
            new(UiText.CourierRewards, UiText.Isk(totals.CourierRewards), UiText.CourierRewardsNote),
            new(UiText.ContractCosts, UiText.Isk(totals.Costs), UiText.ContractCostsNote,
                UiText.ContractCostsDetail(totals.ContractFees, totals.CourierRewardsPaid, totals.CollateralReceived)),
            new(UiText.OpenContracts, UiText.Isk(totals.SalesPending), UiText.OpenContractsNote(totals.PendingCount)),
        ];
        HasIssues = totals.PaymentConflicts > 0 || totals.ItemsUnknown > 0;
        Issues = UiText.ContractIssues(totals.PaymentConflicts, totals.ItemsUnknown);
        _allRows = result.Rows.Select(row => new ContractRowViewModel(row)).ToList();
        ApplyFilter();
        ShowDetail(shownId);
    }

    private void ApplyFilter()
    {
        var term = Search.Trim();

        Table.SetRows(_allRows
            .Where(row => SelectedPurposeFilter.Matches(row.Row) && SelectedStatusFilter.Matches(row.Row))
            .Where(row => term.Length == 0 || row.Content.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                || row.Row.Detail.View.Contract.Title.Contains(term, StringComparison.CurrentCultureIgnoreCase))
            .ToList());
    }

    private void ShowDetail(long? contractId)
    {
        var row = _allRows.FirstOrDefault(candidate => candidate.Row.ContractId == contractId);

        Detail = row is null ? null : new ContractDetailViewModel(row.Row.Detail, SetPurpose);
    }

    private void SetPurpose(long contractId, ContractPurpose? purpose)
    {
        _report.SetPurpose(contractId, purpose);
        Load();
    }
}
