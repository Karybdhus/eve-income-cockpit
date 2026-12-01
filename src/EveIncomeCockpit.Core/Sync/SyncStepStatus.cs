namespace EveIncomeCockpit.Core.Sync;

/// <summary>
/// State of one sync step (one source for one character).
/// </summary>
public enum SyncStepStatus
{
    Pending,
    Running,
    Success,

    /// <summary>The source imported valid data but could not cover everything.</summary>
    Partial,

    Error,

    /// <summary>The app stopped while the step was running; the next manual run continues it.</summary>
    Interrupted,

    /// <summary>The character never granted a scope this source needs; the endpoint was not called.</summary>
    ScopeMissing,

    /// <summary>CCP rejected the token or scope; the character has to be reconnected.</summary>
    AuthorizationMissing,
}
