using EveIncomeCockpit.Core.Sync;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// One source for one character within a run, as stored.
/// </summary>
public sealed record SyncStep(
    long RunId,
    string CharacterId,
    string SourceId,
    SyncStepStatus Status,
    DateTimeOffset UpdatedAt,
    string? ErrorKind,
    string? Message,
    DateTimeOffset? RetryAt)
{
    public bool IsResumable => SyncStepRules.IsResumable(Status, RetryAt is not null);
}
