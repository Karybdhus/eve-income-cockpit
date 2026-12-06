namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>One stored run with its steps; FinishedAt stays empty while steps wait for a retry.</summary>
public sealed record SyncRunInfo(long RunId, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt, IReadOnlyList<SyncStep> Steps);
