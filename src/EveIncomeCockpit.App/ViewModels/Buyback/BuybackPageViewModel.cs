using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Buyback;
using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Buyback;

/// <summary>
/// The buyback page: the item exchanges to the chosen corporation with their check, the corporation's rule and the
/// button that reads the next appraisals from Janice.
/// </summary>
public sealed partial class BuybackPageViewModel : ViewModelBase, IRefreshOnShow
{
    private readonly BuybackReport _report;
    private readonly Action<Uri> _openInBrowser;
    private bool _loading;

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
    private string _allowedGroups = "";

    [ObservableProperty]
    private string _blockedGroups = "";

    [ObservableProperty]
    private string _ruleStatus = "";

    public BuybackPageViewModel(BuybackReport report, ColumnLayoutStore layout, Action<Uri> openInBrowser)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        _openInBrowser = openInBrowser;
        Table = new BuybackTableViewModel(layout);
        Load();
    }

    public BuybackTableViewModel Table { get; }

    public bool HasChoice => Corporations.Count > 1;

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
        var unreadable = await _report.CheckAsync(corporation.CorporationId, CancellationToken.None);
        Load();
        CheckStatus = UiText.BuybackChecked(unreadable, _report.Load(corporation.CorporationId, openOnly: true).Unchecked);
    }

    [RelayCommand]
    private void SaveRules()
    {
        if (SelectedCorporation is not { } corporation)
        {
            return;
        }

        var problem = _report.RuleText.Save(corporation.CorporationId, new BuybackRuleFields(Percent, AllowedGroups, BlockedGroups));
        RuleStatus = problem.Length > 0 ? problem : UiText.BuybackRulesSaved;

        if (problem.Length == 0)
        {
            Load();
        }
    }

    private void Load()
    {
        var result = _report.Load(SelectedCorporation?.CorporationId, openOnly: !ShowClosed);

        _loading = true;
        Corporations = result.Corporations;
        SelectedCorporation = result.Selected;
        _loading = false;

        HasCorporation = result.Selected is not null;
        SeesOnlyOwn = result.Selected is { SeesAll: false };
        HasNoKey = !result.HasKey;
        CanCheck = result.HasKey && result.Unchecked > 0;
        HasRows = result.Rows.Count > 0;
        Table.SetRows(result.Rows.Select(row => new BuybackRowViewModel(row, _openInBrowser)).ToList());
        FillRules(result.Selected);
        OnPropertyChanged(nameof(HasChoice));
    }

    private void FillRules(BuybackCorporation? corporation)
    {
        var fields = corporation is null ? new BuybackRuleFields("", "", "") : _report.RuleText.Of(corporation.CorporationId);

        Percent = fields.Percent;
        AllowedGroups = fields.Allowed;
        BlockedGroups = fields.Blocked;
    }
}
