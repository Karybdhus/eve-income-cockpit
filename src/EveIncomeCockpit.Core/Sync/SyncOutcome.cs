namespace EveIncomeCockpit.Core.Sync;

/// <summary>
/// What a step means for the user, the way the run counts it: still open, running, done, failed for good,
/// waiting for its retry time, or skipped for a missing scope.
/// </summary>
public enum SyncOutcome
{
    Open,
    Running,
    Succeeded,
    Failed,
    Waiting,
    ScopeMissing,
}
