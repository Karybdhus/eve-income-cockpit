namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// The data state of one source for one character across all runs: its newest step, when it last succeeded, and
/// when the next new data can be expected.
/// </summary>
public sealed record SyncSourceState(SyncStep Latest, DateTimeOffset? LastSuccessAt);
