using EveIncomeCockpit.Core.Sync;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// Runs a manual sync: continues an open run or plans a new one, at most two characters at a time,
/// sources of one character one after another. Only one run is active; a second start joins it.
/// A narrow sync (one page's modules) only plans and runs the sources of its scope; steps of other modules in an
/// open run wait for the next full sync. There is no background scheduler.
/// </summary>
public sealed class SyncRunner(SyncRunnerServices services)
{
    public const int MaxParallelCharacters = 2;

    private readonly Lock _gate = new();
    private Task<long>? _active;

    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _active is { IsCompleted: false };
            }
        }
    }

    public Task<long> RunAsync(CancellationToken cancellationToken)
    {
        return RunAsync(SyncScope.Everything, cancellationToken);
    }

    public Task<long> RunAsync(SyncScope scope, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_active is not { IsCompleted: false })
            {
                _active = ExecuteAsync(scope, cancellationToken);
            }

            return _active;
        }
    }

    private async Task<long> ExecuteAsync(SyncScope scope, CancellationToken cancellationToken)
    {
        // Let the caller's lock release before any work starts.
        await Task.Yield();

        var inScope = services.Sources.Where(source => scope.Includes(source.OwningModule)).Select(source => source.Id).ToHashSet(StringComparer.Ordinal);
        var runId = OpenOrStartRun(scope, inScope);
        var due = DueSteps(runId, inScope);
        var options = new ParallelOptions { MaxDegreeOfParallelism = MaxParallelCharacters, CancellationToken = cancellationToken };

        await Parallel.ForEachAsync(due.GroupBy(step => step.CharacterId), options,
            (steps, token) => RunCharacterAsync(steps.ToList(), token)).ConfigureAwait(false);

        Complete(runId);

        return runId;
    }

    // An open run waits for its retry times, but a module enabled meanwhile must not wait for them too, and
    // sources read long ago are read again so the run does not finish on stale data.
    private long OpenOrStartRun(SyncScope scope, HashSet<string> inScope)
    {
        var plan = services.Planner.Plan(scope);

        if (services.Store.OpenRunId() is { } openRunId)
        {
            services.Store.MergePlan(openRunId, plan);
            services.Store.ReopenReadBefore(openRunId, services.Clock.GetUtcNow() - SyncStepRules.ReadStaysCurrent, inScope);
            return openRunId;
        }

        return services.Store.StartRun(plan);
    }

    // Steps with a retry time in the future stay open for a later run instead of being called early.
    // The catalog lists a source after the data it looks up (item names after transactions, ledger, colonies);
    // the store returns steps by id, which would run every lookup before its data on a first sync.
    private List<SyncStep> DueSteps(long runId, HashSet<string> inScope)
    {
        var now = services.Clock.GetUtcNow();
        var position = services.Sources.Select((source, index) => (source.Id, index)).ToDictionary(pair => pair.Id, pair => pair.index);

        return services.Store.Steps(runId)
            .Where(step => inScope.Contains(step.SourceId) && step.IsResumable && (step.RetryAt is null || step.RetryAt <= now))
            .OrderBy(step => position.GetValueOrDefault(step.SourceId, int.MaxValue))
            .ToList();
    }

    private async ValueTask RunCharacterAsync(List<SyncStep> steps, CancellationToken cancellationToken)
    {
        foreach (var step in steps)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var source = services.Sources.FirstOrDefault(candidate => candidate.Id == step.SourceId);

            if (source is null)
            {
                services.Store.UpdateStep(step.RunId, step.CharacterId, step.SourceId,
                    new SyncStepUpdate(SyncStepStatus.Error, "UnknownSource", "This data source no longer exists."));
                continue;
            }

            var context = new SyncSourceContext(step.CharacterId, services.Esi, services.Pages);
            await services.Executor.ExecuteAsync(step, source, context, cancellationToken).ConfigureAwait(false);
        }
    }

    // A character counts as completely synced only when its run covers every source a full sync would plan,
    // so a narrow sync of one page never moves the last full sync time.
    private void Complete(long runId)
    {
        var steps = services.Store.Steps(runId);
        var fullPlan = services.Planner.Plan().ToLookup(step => step.CharacterId, step => step.SourceId);

        foreach (var character in steps.GroupBy(step => step.CharacterId))
        {
            var covered = fullPlan[character.Key].All(sourceId => character.Any(step => step.SourceId == sourceId));

            if (covered && SyncStepRules.IsCompleteSuccess(character.Select(step => step.Status)))
            {
                services.Store.RecordCompleteSync(character.Key);
            }
        }

        if (!steps.Any(step => step.IsResumable))
        {
            services.Store.FinishRun(runId);
        }
    }
}
