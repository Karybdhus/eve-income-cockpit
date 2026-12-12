namespace EveIncomeCockpit.App.ViewModels.Sync;

/// <summary>
/// Which characters of the current run show their steps. The fold state survives every refresh, so the list does
/// not jump while the user reads it. A filter opens every shown character; folds made under a filter are kept apart
/// and forgotten when the filter changes, so clearing the filter brings back the user's own folds.
/// </summary>
public sealed class SyncFoldState
{
    private readonly HashSet<string> _expanded = new(StringComparer.Ordinal);
    private readonly HashSet<string> _closedWhileFiltering = new(StringComparer.Ordinal);
    private bool _shownWithFilter;

    /// <summary>Takes over the folds of the characters shown until now, before the list is rebuilt.</summary>
    public void Remember(IEnumerable<SyncCharacterViewModel> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);

        foreach (var character in shown)
        {
            if (_shownWithFilter)
            {
                Set(_closedWhileFiltering, character.CharacterId, !character.IsExpanded);
            }
            else
            {
                Set(_expanded, character.CharacterId, character.IsExpanded);
            }
        }
    }

    /// <summary>Whether a character of the rebuilt list shows its steps.</summary>
    public Func<string, bool> OpenFor(bool filterActive, bool filterChanged)
    {
        if (filterChanged)
        {
            _closedWhileFiltering.Clear();
        }

        _shownWithFilter = filterActive;

        return filterActive ? id => !_closedWhileFiltering.Contains(id) : _expanded.Contains;
    }

    private static void Set(HashSet<string> set, string id, bool contained)
    {
        if (contained)
        {
            set.Add(id);
        }
        else
        {
            set.Remove(id);
        }
    }
}
