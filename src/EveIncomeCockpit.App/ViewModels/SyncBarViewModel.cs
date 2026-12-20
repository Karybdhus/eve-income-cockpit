using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Diagnostics;
using EveIncomeCockpit.App.Updates;
using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// The sync buttons in the header of every page (everything, or only the data of the visible page), with a progress bar while it runs and a short result of the last
/// run. After a run the shell reloads the visible page and the review footer, so new data appears without navigating.
/// </summary>
public sealed partial class SyncBarViewModel : ViewModelBase, IDisposable
{
    private static readonly TimeSpan CountdownInterval = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromSeconds(1);

    private readonly AppServices _services;
    private readonly Action _dataChanged;
    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _progressTimer;
    private readonly StaticDataRefresh _staticData;

    [ObservableProperty]
    private string _countdown = "";

    [ObservableProperty]
    private string _message = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncNowCommand))]
    [NotifyCanExecuteChangedFor(nameof(SyncPageCommand))]
    private bool _isSyncing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPageSync))]
    [NotifyCanExecuteChangedFor(nameof(SyncPageCommand))]
    private SyncScope? _pageScope;

    [ObservableProperty]
    private string _pageSyncLabel = UiText.SyncThisPage;

    [ObservableProperty]
    private double _progressDone;

    [ObservableProperty]
    private double _progressTotal = 1;

    public SyncBarViewModel(AppServices services, Action dataChanged)
    {
        _services = services;
        _dataChanged = dataChanged;
        _staticData = new StaticDataRefresh(
            services.RecipeUpdater.NewerBuildAsync,
            services.RecipeUpdater.DownloadAsync,
            services.DataVersion.Bump,
            error => ErrorReporting.Log.Write("static data update", error));
        _timer = new DispatcherTimer(CountdownInterval, DispatcherPriority.Background, (_, _) => UpdateCountdown());
        _timer.Start();
        _progressTimer = new DispatcherTimer(ProgressInterval, DispatcherPriority.Background, (_, _) => UpdateProgress());
        UpdateCountdown();
    }

    /// <summary>Raised about every second while a sync runs and once when it ends, so the sync page can follow.</summary>
    public event EventHandler? Progressed;

    public bool HasPageSync => PageScope is not null;

    /// <summary>Follows the visible page, so the page sync button reads that page's data.</summary>
    public void ShowPage(SyncScope? scope, string label)
    {
        PageScope = scope;
        PageSyncLabel = label;
    }

    public void Dispose()
    {
        _timer.Stop();
        _progressTimer.Stop();
    }

    [RelayCommand(CanExecute = nameof(CanSync))]
    private Task SyncNowAsync()
    {
        return SyncAsync(SyncScope.Everything);
    }

    [RelayCommand(CanExecute = nameof(CanSyncPage))]
    private Task SyncPageAsync()
    {
        return PageScope is { } scope ? SyncAsync(scope) : Task.CompletedTask;
    }

    private async Task SyncAsync(SyncScope scope)
    {
        IsSyncing = true;
        Message = UiText.SyncRunning;
        _progressTimer.Start();

        try
        {
            // Static data updates belong to the full sync; a page sync only reads that page's data.
            if (scope.IsEverything)
            {
                await _staticData.RunAsync(new Progress<int>(percent => Message = UiText.StaticDataUpdating(percent)), CancellationToken.None);
                Message = UiText.SyncRunning;
            }

            var runId = await _services.Sync.RunAsync(scope, CancellationToken.None);
            Message = DescribeRun(_services.SyncRuns.Steps(runId));
        }
        finally
        {
            _progressTimer.Stop();
            IsSyncing = false;
            Progressed?.Invoke(this, EventArgs.Empty);
            _dataChanged();
            UpdateCountdown();
        }
    }

    private void UpdateProgress()
    {
        if (_services.SyncHistory.Latest() is { } run)
        {
            var progress = SyncProgress.Of(run.Steps.Select(step => (step.Status, step.RetryAt is not null)));
            ProgressTotal = Math.Max(1, progress.Total);
            ProgressDone = progress.Done;
            Message = UiText.SyncProgressShort(progress);
        }

        Progressed?.Invoke(this, EventArgs.Empty);
    }

    // Shows when new data can be expected; before that a sync only repeats cached answers.
    private void UpdateCountdown()
    {
        var next = _services.SyncReadiness.NextFullSync();
        Countdown = next is { } time ? UiText.NextFullSync(time, time - _services.Clock.GetUtcNow()) : UiText.FullSyncReady;
    }

    private bool CanSync()
    {
        return !IsSyncing;
    }

    private bool CanSyncPage()
    {
        return !IsSyncing && PageScope is not null;
    }

    private static string DescribeRun(IReadOnlyList<SyncStep> steps)
    {
        if (steps.Count == 0)
        {
            return UiText.SyncNothingToDo;
        }

        var succeeded = steps.Count(step => step.Status is SyncStepStatus.Success or SyncStepStatus.Partial);
        var waiting = steps.Where(step => step.IsResumable).ToList();
        var failed = steps.Count - succeeded - waiting.Count;

        return UiText.SyncSummary(succeeded, failed, waiting.Count, waiting.Min(step => step.RetryAt));
    }
}
