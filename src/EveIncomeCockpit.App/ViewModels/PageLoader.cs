using System.Runtime.ExceptionServices;

using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// Loads a page's report off the UI thread and shows only the newest result. Reports read the whole history, which
/// would freeze the window. At most one load runs: a period clicked meanwhile waits and replaces any older wish, and
/// the running load's result is dropped once a newer one is queued.
/// </summary>
public sealed partial class PageLoader : ObservableObject
{
    private Func<Action>? _queued;
    private bool _running;

    [ObservableProperty]
    private bool _isLoading;

    /// <summary>
    /// Switched on by the running app. Tests and the screenshot tool load synchronously, so a page holds its
    /// figures as soon as it is constructed.
    /// </summary>
    public static bool InBackground { get; set; }

    /// <summary>Receives a load that failed in the background; without a handler it is rethrown on the UI thread.</summary>
    public static Action<Exception>? Failed { get; set; }

    /// <param name="load">Runs in the background; reads every input it needs from the UI before it is passed in.</param>
    /// <param name="apply">Runs on the UI thread with the result.</param>
    public void Run<T>(Func<T> load, Action<T> apply)
    {
        ArgumentNullException.ThrowIfNull(load);
        ArgumentNullException.ThrowIfNull(apply);

        if (!InBackground)
        {
            apply(load());
            return;
        }

        Func<Action> job = () =>
        {
            var result = load();

            return () => apply(result);
        };

        if (_running)
        {
            _queued = job;
            return;
        }

        _ = RunInBackgroundAsync(job);
    }

    // Called on the UI thread; the result is handed back to it explicitly, whatever the caller's context.
    private async Task RunInBackgroundAsync(Func<Action> job)
    {
        _running = true;
        IsLoading = true;
        Action? show = null;
        Exception? failure = null;

        try
        {
            show = await Task.Run(job).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            failure = error;
        }

        await Dispatcher.UIThread.InvokeAsync(() => Finish(show, failure));
    }

    private void Finish(Action? show, Exception? failure)
    {
        if (_queued is { } next)
        {
            // A newer wish came in while this load ran: its result is outdated.
            _queued = null;
            _ = RunInBackgroundAsync(next);
            return;
        }

        _running = false;
        IsLoading = false;

        try
        {
            if (failure is not null)
            {
                Report(failure);
            }
            else
            {
                show?.Invoke();
            }
        }
        catch (Exception error)
        {
            Report(error);
        }
    }

    // A failed load must not vanish in an unobserved task: the app logs it, otherwise it surfaces like a crash on the UI thread.
    private static void Report(Exception error)
    {
        if (Failed is { } failed)
        {
            failed(error);
            return;
        }

        Dispatcher.UIThread.Post(() => ExceptionDispatchInfo.Throw(error));
    }
}
