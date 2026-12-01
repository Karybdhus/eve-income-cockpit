using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Characters;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// Decides which sources run for which character: connected characters, enabled modules only.
/// A source whose scopes were not granted is planned as scope missing and its endpoint is never called.
/// </summary>
public sealed class SyncPlanner(CharacterStore characters, IReadOnlyList<ISyncSource> sources)
{
    public IReadOnlyList<PlannedStep> Plan()
    {
        var steps = new List<PlannedStep>();

        foreach (var character in characters.List().Where(record => record.IsConnected))
        {
            steps.AddRange(PlanCharacter(character));
        }

        return steps;
    }

    private IEnumerable<PlannedStep> PlanCharacter(CharacterRecord character)
    {
        var granted = character.GrantedScopes.ToHashSet(StringComparer.Ordinal);

        foreach (var source in sources.Where(source => character.EnabledModules.Contains(source.OwningModule)))
        {
            var status = source.RequiredScopes.All(granted.Contains) ? SyncStepStatus.Pending : SyncStepStatus.ScopeMissing;

            yield return new PlannedStep(character.CharacterId, source.Id, status);
        }
    }
}
