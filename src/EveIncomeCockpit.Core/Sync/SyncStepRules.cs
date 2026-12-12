namespace EveIncomeCockpit.Core.Sync;

/// <summary>
/// Which step states a later manual run continues, what each state means for the user and which count as a
/// complete character sync.
/// </summary>
public static class SyncStepRules
{
    /// <summary>
    /// How long a read source counts as current inside an open run. A run continued later reads older sources again:
    /// the wealth snapshot at its end needs assets and orders from the last 90 minutes, and a lookup must not work on
    /// data that has moved on since. ETag and cache times keep the repeated reads cheap.
    /// </summary>
    public static readonly TimeSpan ReadStaysCurrent = TimeSpan.FromMinutes(30);

    /// <summary>
    /// A partial import counts as succeeded because its data is in; an error with a retry time only waits,
    /// while a missing login or an error without a retry time needs the user.
    /// </summary>
    public static SyncOutcome Outcome(SyncStepStatus status, bool hasRetryTime)
    {
        return status switch
        {
            SyncStepStatus.Pending or SyncStepStatus.Interrupted => SyncOutcome.Open,
            SyncStepStatus.Running => SyncOutcome.Running,
            SyncStepStatus.Success or SyncStepStatus.Partial => SyncOutcome.Succeeded,
            SyncStepStatus.Error => hasRetryTime ? SyncOutcome.Waiting : SyncOutcome.Failed,
            SyncStepStatus.ScopeMissing => SyncOutcome.ScopeMissing,
            SyncStepStatus.AuthorizationMissing => SyncOutcome.Failed,
            _ => SyncOutcome.Failed,
        };
    }

    /// <summary>
    /// Steps a manual run picks up again. Errors with a retry time (rate limit, ESI down, timeout)
    /// are resumable; authorization problems and missing scopes need the user first.
    /// </summary>
    public static bool IsResumable(SyncStepStatus status, bool hasRetryTime)
    {
        return status switch
        {
            SyncStepStatus.Pending or SyncStepStatus.Running or SyncStepStatus.Interrupted => true,
            SyncStepStatus.Error => hasRetryTime,
            _ => false,
        };
    }

    /// <summary>Only a run where every step of the character succeeded fully updates its last sync time.</summary>
    public static bool IsCompleteSuccess(IEnumerable<SyncStepStatus> characterSteps)
    {
        ArgumentNullException.ThrowIfNull(characterSteps);

        var steps = characterSteps.ToList();

        return steps.Count > 0 && steps.TrueForAll(status => status == SyncStepStatus.Success);
    }
}
