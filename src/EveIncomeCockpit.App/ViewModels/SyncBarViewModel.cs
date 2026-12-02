using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// The sync button in the header of every page, with a short result of the last run.
/// After a run the shell reloads the visible page and the review footer, so new data appears without navigating.
/// </summary>
public sealed partial class SyncBarViewModel : ViewModelBase, IDisposable
{
    private static readonly TimeSpan CountdownInterval = TimeSpan.FromSeconds(20);

    private readonly AppServices _services;
    private readonly Action _dataChanged;
    private readonly DispatcherTimer _timer;

    [ObservableProperty]
    private string _countdown = "";

    [ObservableProperty]
    private string _message = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncNowCommand))]
    private bool _isSyncing;

    public SyncBarViewModel(AppServices services, Action dataChanged)
    {
        _services = services;
        _dataChanged = dataChanged;
        _timer = new DispatcherTimer(CountdownInterval, DispatcherPriority.Background, (_, _) => UpdateCountdown());
        _timer.Start();
        UpdateCountdown();
    }

    public void Dispose()
    {
        _timer.Stop();
    }

    [RelayCommand(CanExecute = nameof(CanSync))]
    private async Task SyncNowAsync()
    {
        IsSyncing = true;
        Message = UiText.SyncRunning;

        try
        {
            var runId = await _services.Sync.RunAsync(CancellationToken.None);
            Message = DescribeRun(_services.SyncRuns.Steps(runId));
        }
        finally
        {
            IsSyncing = false;
            _dataChanged();
            UpdateCountdown();
        }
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
