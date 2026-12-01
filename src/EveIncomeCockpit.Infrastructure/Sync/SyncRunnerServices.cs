using EveIncomeCockpit.Infrastructure.Esi;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// Collaborators of <see cref="SyncRunner"/>.
/// </summary>
public sealed record SyncRunnerServices(
    SyncRunStore Store,
    SyncPlanner Planner,
    SyncStepExecutor Executor,
    IReadOnlyList<ISyncSource> Sources,
    EsiClient Esi,
    EsiPageReader Pages,
    TimeProvider Clock);
