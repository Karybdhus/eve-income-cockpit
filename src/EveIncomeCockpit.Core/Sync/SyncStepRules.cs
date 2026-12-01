namespace EveIncomeCockpit.Core.Sync;

/// <summary>
/// Which step states a later manual run continues and which count as a complete character sync.
/// </summary>
public static class SyncStepRules
{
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
