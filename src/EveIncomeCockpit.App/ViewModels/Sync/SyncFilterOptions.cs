using EveIncomeCockpit.Core.Sync;

namespace EveIncomeCockpit.App.ViewModels.Sync;

/// <summary>
/// A choice of the status filter: a label and which rows it keeps. "Problems" keeps exactly the rows the page
/// marks in the warning colour; the other choices follow the counts of the run.
/// </summary>
public sealed record SyncStatusFilterOption(string Label, Func<ISyncResultRow, bool> Matches)
{
    public static IReadOnlyList<SyncStatusFilterOption> All =>
    [
        new(UiText.AllStatuses, _ => true),
        new(UiText.SyncProblemsOnly, row => row.IsProblem),
        new(UiText.SyncFailedOnly, row => row.Outcome == SyncOutcome.Failed),
        new(UiText.SyncWaitingOnly, row => row.Outcome == SyncOutcome.Waiting),
        new(UiText.SyncSucceededOnly, row => row.Outcome == SyncOutcome.Succeeded),
        new(UiText.SyncScopeMissingOnly, row => row.Outcome == SyncOutcome.ScopeMissing),
        new(UiText.SyncOpenOnly, row => row.Outcome is SyncOutcome.Open or SyncOutcome.Running),
    ];

    public override string ToString()
    {
        return Label;
    }
}

/// <summary>A choice of the character filter: all characters (no id) or one character.</summary>
public sealed record SyncCharacterFilterOption(string? CharacterId, string Label)
{
    public static SyncCharacterFilterOption Everyone => new(null, UiText.AllCharacters);

    public bool Matches(ISyncResultRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return CharacterId is null || string.Equals(CharacterId, row.CharacterId, StringComparison.Ordinal);
    }

    public override string ToString()
    {
        return Label;
    }
}
