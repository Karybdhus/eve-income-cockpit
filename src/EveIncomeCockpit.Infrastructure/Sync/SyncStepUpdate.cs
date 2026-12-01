using EveIncomeCockpit.Core.Sync;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// A new state for a step, with the error details when it failed.
/// </summary>
public sealed record SyncStepUpdate(
    SyncStepStatus Status,
    string? ErrorKind = null,
    string? Message = null,
    DateTimeOffset? RetryAt = null);
