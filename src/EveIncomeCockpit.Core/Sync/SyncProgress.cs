namespace EveIncomeCockpit.Core.Sync;

/// <summary>
/// How far a run got: every step is open, succeeded, failed, waiting for its retry time or skipped for a missing
/// scope. Waiting steps count as done for the progress bar, because the run cannot do more until their time.
/// </summary>
public sealed record SyncProgress(int Total, int Open, int Running, int Succeeded, int Failed, int Waiting, int ScopeMissing)
{
    public static SyncProgress Empty { get; } = new(0, 0, 0, 0, 0, 0, 0);

    public int Done => Total - Open - Running;

    public static SyncProgress Of(IEnumerable<(SyncStepStatus Status, bool HasRetryTime)> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);

        var list = steps.ToList();

        return new SyncProgress(
            list.Count,
            list.Count(step => step.Status is SyncStepStatus.Pending or SyncStepStatus.Interrupted),
            list.Count(step => step.Status == SyncStepStatus.Running),
            list.Count(step => step.Status is SyncStepStatus.Success or SyncStepStatus.Partial),
            list.Count(step => step.Status == SyncStepStatus.AuthorizationMissing || (step.Status == SyncStepStatus.Error && !step.HasRetryTime)),
            list.Count(step => step.Status == SyncStepStatus.Error && step.HasRetryTime),
            list.Count(step => step.Status == SyncStepStatus.ScopeMissing));
    }
}
