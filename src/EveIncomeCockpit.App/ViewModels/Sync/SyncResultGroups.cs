using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.App.ViewModels.Sync;

/// <summary>
/// Groups the sync results by character, sorted by name, and keeps only the rows the filter lets through.
/// A character without a matching row is left out.
/// </summary>
public static class SyncResultGroups
{
    /// <summary>
    /// The steps of the run per character; isOpen says which characters show their steps.
    /// </summary>
    public static IReadOnlyList<SyncCharacterViewModel> Characters(
        IReadOnlyList<SyncStep> steps, Func<string, string> nameOf, SyncResultFilterViewModel filter, Func<string, bool> isOpen)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(nameOf);
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(isOpen);

        var groups = new List<SyncCharacterViewModel>();

        foreach (var character in steps.GroupBy(step => step.CharacterId).OrderBy(group => nameOf(group.Key), StringComparer.CurrentCulture))
        {
            var rows = character.Select(step => new SyncStepRowViewModel(step)).ToList();
            var shown = rows.Where(filter.Matches).ToList();

            if (shown.Count == 0)
            {
                continue;
            }

            var progress = SyncProgress.Of(character.Select(step => (step.Status, step.RetryAt is not null)));
            var summary = UiText.CharacterSyncSummary(nameOf(character.Key), progress);
            groups.Add(new SyncCharacterViewModel(character.Key, summary, rows.Exists(row => row.IsProblem), shown, isOpen(character.Key)));
        }

        return groups;
    }

    /// <summary>The newest state of every source per character.</summary>
    public static IReadOnlyList<SyncSourceGroupViewModel> Sources(
        IReadOnlyList<SyncSourceState> states, Func<string, string> nameOf, SyncResultFilterViewModel filter)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(nameOf);
        ArgumentNullException.ThrowIfNull(filter);

        return states
            .GroupBy(state => state.Latest.CharacterId)
            .OrderBy(group => nameOf(group.Key), StringComparer.CurrentCulture)
            .Select(group => new SyncSourceGroupViewModel(nameOf(group.Key), group.Select(state => new SyncSourceRowViewModel(state)).Where(filter.Matches).ToList()))
            .Where(group => group.Rows.Count > 0)
            .ToList();
    }
}
