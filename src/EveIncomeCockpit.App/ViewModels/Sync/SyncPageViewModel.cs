using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.App.ViewModels.Sync;

/// <summary>
/// What the sync does and did: the current run with its progress and every step, the data state of every source,
/// and the history of past runs. Follows a running sync through the header's progress events. The run and the data
/// state share one filter; a refresh keeps it and the fold state of every character.
/// </summary>
public sealed partial class SyncPageViewModel : ViewModelBase, IRefreshOnShow
{
    private const int RunsPerPage = 10;

    private readonly AppServices _services;
    private readonly SyncBarViewModel _bar;
    private readonly SyncFoldState _folds = new();
    private IReadOnlyList<SyncStep> _steps = [];
    private IReadOnlyList<SyncSourceState> _states = [];
    private Func<string, string> _nameOf = id => id;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRunTab), nameof(IsSourcesTab), nameof(IsHistoryTab))]
    private SyncTab _tab = SyncTab.Run;

    [ObservableProperty]
    private bool _hasRun;

    [ObservableProperty]
    private string _runState = "";

    [ObservableProperty]
    private string _runTimes = "";

    [ObservableProperty]
    private string _runCounts = "";

    [ObservableProperty]
    private string _runningNow = "";

    [ObservableProperty]
    private string _runFilterSummary = "";

    [ObservableProperty]
    private string _sourcesFilterSummary = "";

    [ObservableProperty]
    private double _progressDone;

    [ObservableProperty]
    private double _progressTotal = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageLabel))]
    [NotifyCanExecuteChangedFor(nameof(NewerCommand), nameof(OlderCommand))]
    private int _page;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageLabel))]
    [NotifyCanExecuteChangedFor(nameof(OlderCommand))]
    private int _pageCount = 1;

    public SyncPageViewModel(AppServices services, SyncBarViewModel bar)
    {
        ArgumentNullException.ThrowIfNull(bar);

        _services = services;
        _bar = bar;
        _bar.Progressed += (_, _) => Refresh();
        Filter.Changed += (_, _) => ApplyFilter(filterChanged: true);
    }

    public SyncResultFilterViewModel Filter { get; } = new();

    public bool IsRunTab => Tab == SyncTab.Run;

    public bool IsSourcesTab => Tab == SyncTab.Sources;

    public bool IsHistoryTab => Tab == SyncTab.History;

    public string PageLabel => $"{Page + 1} / {PageCount}";

    public ObservableCollection<SyncCharacterViewModel> Characters { get; } = [];

    public ObservableCollection<SyncSourceGroupViewModel> Sources { get; } = [];

    public ObservableCollection<SyncRunRowViewModel> Runs { get; } = [];

    public void Refresh()
    {
        var names = _services.Characters.List().ToDictionary(character => character.CharacterId, character => character.Name, StringComparer.Ordinal);
        _nameOf = id => names.TryGetValue(id, out var name) ? name : id;

        LoadRun();
        _states = _services.SyncHistory.SourceStates();
        OfferCharacters();
        ApplyFilter(filterChanged: false);
        LoadHistory();
    }

    [RelayCommand]
    private void ShowTab(SyncTab tab)
    {
        Tab = tab;
    }

    [RelayCommand(CanExecute = nameof(CanShowNewer))]
    private void Newer()
    {
        Page--;
        LoadHistory();
    }

    [RelayCommand(CanExecute = nameof(CanShowOlder))]
    private void Older()
    {
        Page++;
        LoadHistory();
    }

    private bool CanShowNewer()
    {
        return Page > 0;
    }

    private bool CanShowOlder()
    {
        return Page + 1 < PageCount;
    }

    private void LoadRun()
    {
        var run = _services.SyncHistory.Latest();
        HasRun = run is not null;
        _steps = run?.Steps ?? [];

        if (run is null)
        {
            return;
        }

        var progress = ProgressOf(run.Steps);
        var running = _bar.IsSyncing || _services.Sync.IsRunning;
        RunState = UiText.SyncRunState(running, run.FinishedAt, progress);
        RunTimes = UiText.SyncTimes(run.StartedAt, run.FinishedAt, _services.Clock.GetUtcNow());
        RunCounts = UiText.SyncCounts(progress);
        ProgressTotal = Math.Max(1, progress.Total);
        ProgressDone = progress.Done;
        RunningNow = RunningText(run.Steps, _nameOf);
    }

    private void OfferCharacters()
    {
        var ids = _steps.Select(step => step.CharacterId).Concat(_states.Select(state => state.Latest.CharacterId)).Distinct(StringComparer.Ordinal);
        Filter.OfferCharacters(ids.Select(id => (id, _nameOf(id))));
    }

    private void ApplyFilter(bool filterChanged)
    {
        _folds.Remember(Characters);
        var isOpen = _folds.OpenFor(Filter.IsActive, filterChanged);

        Replace(Characters, SyncResultGroups.Characters(_steps, _nameOf, Filter, isOpen));
        Replace(Sources, SyncResultGroups.Sources(_states, _nameOf, Filter));

        RunFilterSummary = UiText.SyncFilterSummary(Characters.Sum(character => character.Steps.Count), _steps.Count);
        SourcesFilterSummary = UiText.SyncFilterSummary(Sources.Sum(group => group.Rows.Count), _states.Count);
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();

        foreach (var item in items)
        {
            target.Add(item);
        }
    }

    private void LoadHistory()
    {
        PageCount = Math.Max(1, (int)Math.Ceiling(_services.SyncHistory.RunCount() / (double)RunsPerPage));
        Page = Math.Clamp(Page, 0, PageCount - 1);
        var now = _services.Clock.GetUtcNow();
        Runs.Clear();

        foreach (var run in _services.SyncHistory.Runs(Page * RunsPerPage, RunsPerPage))
        {
            Runs.Add(new SyncRunRowViewModel(run, now));
        }
    }

    private static string RunningText(IReadOnlyList<SyncStep> steps, Func<string, string> nameOf)
    {
        var running = steps.Where(step => step.Status == SyncStepStatus.Running).Select(step => $"{nameOf(step.CharacterId)} / {UiText.SourceName(step.SourceId)}").ToList();

        return running.Count == 0 ? UiText.NothingRunning : string.Join(" · ", running);
    }

    private static SyncProgress ProgressOf(IEnumerable<SyncStep> steps)
    {
        return SyncProgress.Of(steps.Select(step => (step.Status, step.RetryAt is not null)));
    }
}

/// <summary>The tabs of the sync page.</summary>
public enum SyncTab
{
    Run,
    Sources,
    History,
}
