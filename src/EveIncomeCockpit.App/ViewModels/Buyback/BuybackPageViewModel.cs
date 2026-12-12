using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Buyback;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels.Contracts;

namespace EveIncomeCockpit.App.ViewModels.Buyback;

/// <summary>
/// The buyback page: the item exchanges to the chosen corporation with their check, the corporation's rule and the
/// button that reads the next appraisals from Janice.
/// </summary>
public sealed partial class BuybackPageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    public PageLoader Loader { get; } = new();

    private readonly BuybackReport _report;
    private readonly Action<Uri> _openInBrowser;
    private bool _loading;
    private IReadOnlySet<int> _allowed = new HashSet<int>();
    private IReadOnlySet<int> _blocked = new HashSet<int>();

    [ObservableProperty]
    private IReadOnlyList<BuybackCorporation> _corporations = [];

    [ObservableProperty]
    private BuybackCorporation? _selectedCorporation;

    [ObservableProperty]
    private bool _showClosed;

    [ObservableProperty]
    private bool _hasCorporation;

    [ObservableProperty]
    private bool _hasRows;

    [ObservableProperty]
    private bool _seesOnlyOwn;

    [ObservableProperty]
    private bool _hasNoKey;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckCommand))]
    private bool _canCheck;

    [ObservableProperty]
    private string _checkStatus = "";

    [ObservableProperty]
    private string _percent = "";

    [ObservableProperty]
    private string _tolerance = "";

    [ObservableProperty]
    private string _jitaPricesAt = "";

    [ObservableProperty]
    private string _allowedGroups = "";

    [ObservableProperty]
    private string _blockedGroups = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSummary))]
    private ContractSummaryViewModel? _summary;

    [ObservableProperty]
    private bool _rulesChanged;

    [ObservableProperty]
    private string _ruleStatus = "";

    public BuybackPageViewModel(BuybackReport report, ColumnLayoutStore layout, Action<Uri> openInBrowser)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        _openInBrowser = openInBrowser;
        Table = new BuybackTableViewModel(layout);
        Table.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(BuybackTableViewModel.SelectedRow))
            {
                Summary = Table.SelectedRow?.Summary;
            }
        };
        Groups = new GroupPickerViewModel(TakeGroups);
        Load();
    }

    public BuybackTableViewModel Table { get; }

    public GroupPickerViewModel Groups { get; }

    public bool HasChoice => Corporations.Count > 1;

    public bool HasSummary => Summary is not null;

    public void Refresh()
    {
        Load();
    }

    partial void OnSelectedCorporationChanged(BuybackCorporation? value)
    {
        if (!_loading)
        {
            Load();
        }
    }

    partial void OnShowClosedChanged(bool value)
    {
        Load();
    }

    [RelayCommand(CanExecute = nameof(CanCheck))]
    private async Task CheckAsync()
    {
        if (SelectedCorporation is not { } corporation)
        {
            return;
        }

        CanCheck = false;
        CheckStatus = UiText.BuybackChecking;
        var unreadable = await _report.CheckAsync(corporation.CorporationId, !ShowClosed, CancellationToken.None);
        Load();
        CheckStatus = UiText.BuybackChecked(unreadable, _report.Load(corporation.CorporationId, !ShowClosed).Unchecked);
    }

    partial void OnPercentChanged(string value)
    {
        RulesChanged = !_loading;
    }

    partial void OnToleranceChanged(string value)
    {
        RulesChanged = !_loading;
    }

    [RelayCommand]
    private void PickGroups()
    {
        Groups.Open(_report.RuleText.Groups(Fields()), _allowed, _blocked);
    }

    [RelayCommand]
    private void SaveRules()
    {
        if (SelectedCorporation is not { } corporation)
        {
            return;
        }

        var problem = _report.RuleText.Save(corporation.CorporationId, Fields());
        RuleStatus = problem.Length > 0 ? problem : UiText.BuybackRulesSaved;

        if (problem.Length == 0)
        {
            Load();
        }
    }

    private void Load()
    {
        var corporationId = SelectedCorporation?.CorporationId;
        var openOnly = !ShowClosed;
        Loader.Run(() => _report.Load(corporationId, openOnly: openOnly), Apply);
    }

    private void Apply(BuybackReportResult result)
    {
        _loading = true;
        Corporations = result.Corporations;
        SelectedCorporation = result.Selected;
        _loading = false;

        HasCorporation = result.Selected is not null;
        SeesOnlyOwn = result.Selected is { SeesAll: false };
        HasNoKey = !result.HasKey;
        CanCheck = result.HasKey && result.Unchecked > 0;
        HasRows = result.Rows.Count > 0;
        JitaPricesAt = result.JitaPricesAt is { } observedAt ? UiText.BuybackJitaPricesAt(observedAt) : "";
        var shownId = Table.SelectedRow?.ContractId;
        var rows = result.Rows.Select(row => new BuybackRowViewModel(row, _openInBrowser)).ToList();
        Table.SetRows(rows);
        Table.SelectedRow = rows.FirstOrDefault(row => row.ContractId == shownId);
        FillRules(result.Selected);
        OnPropertyChanged(nameof(HasChoice));
    }

    private void FillRules(BuybackCorporation? corporation)
    {
        var fields = corporation is null ? new BuybackRuleFields("", new HashSet<int>(), new HashSet<int>()) : _report.RuleText.Of(corporation.CorporationId);

        _loading = true;
        Percent = fields.Percent;
        Tolerance = fields.Tolerance;
        _loading = false;
        ShowGroups(fields.Allowed, fields.Blocked);
        RulesChanged = false;
    }

    private BuybackRuleFields Fields()
    {
        return new BuybackRuleFields(Percent, _allowed, _blocked) { Tolerance = Tolerance };
    }

    private void TakeGroups(IReadOnlySet<int> allowed, IReadOnlySet<int> blocked)
    {
        ShowGroups(allowed, blocked);
        RulesChanged = true;
        RuleStatus = "";
    }

    private void ShowGroups(IReadOnlySet<int> allowed, IReadOnlySet<int> blocked)
    {
        _allowed = allowed;
        _blocked = blocked;
        AllowedGroups = allowed.Count == 0 ? UiText.AllGroups : _report.RuleText.Names(allowed);
        BlockedGroups = blocked.Count == 0 ? UiText.NoGroups : _report.RuleText.Names(blocked);
    }
}
