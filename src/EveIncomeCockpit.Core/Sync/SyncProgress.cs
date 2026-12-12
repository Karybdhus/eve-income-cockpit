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

        var outcomes = steps.Select(step => SyncStepRules.Outcome(step.Status, step.HasRetryTime)).ToList();

        return new SyncProgress(
            outcomes.Count,
            outcomes.Count(outcome => outcome == SyncOutcome.Open),
            outcomes.Count(outcome => outcome == SyncOutcome.Running),
            outcomes.Count(outcome => outcome == SyncOutcome.Succeeded),
            outcomes.Count(outcome => outcome == SyncOutcome.Failed),
            outcomes.Count(outcome => outcome == SyncOutcome.Waiting),
            outcomes.Count(outcome => outcome == SyncOutcome.ScopeMissing));
    }
}
