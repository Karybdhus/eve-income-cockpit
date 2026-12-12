using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.App.ViewModels.Sync;

/// <summary>A row of the sync results, as the filter sees it.</summary>
public interface ISyncResultRow
{
    string CharacterId { get; }

    string Source { get; }

    string Status { get; }

    string? Detail { get; }

    SyncOutcome Outcome { get; }

    bool IsProblem { get; }
}

/// <summary>One source of one character in a run. The technical message stays in the tooltip.</summary>
public sealed class SyncStepRowViewModel(SyncStep step) : ISyncResultRow
{
    public string CharacterId { get; } = step.CharacterId;

    public string Source { get; } = UiText.SourceName(step.SourceId);

    public string Status { get; } = UiText.StepStatus(step.Status, step.ErrorKind, step.RetryAt);

    public string? Detail { get; } = step.Message;

    public SyncOutcome Outcome { get; } = SyncStepRules.Outcome(step.Status, step.RetryAt is not null);

    public bool IsProblem { get; } = SyncRowRules.IsProblem(step.Status);

    public bool IsFine => !IsProblem;
}

/// <summary>
/// The steps of one character in a run that pass the filter, folded away unless the user opens them.
/// The summary and the warning colour always describe all steps of the character.
/// </summary>
public sealed partial class SyncCharacterViewModel(
    string characterId, string summary, bool hasProblems, IReadOnlyList<SyncStepRowViewModel> steps, bool expanded) : ObservableObject
{
    [ObservableProperty]
    private bool _isExpanded = expanded;

    public string CharacterId { get; } = characterId;

    public string Summary { get; } = summary;

    public IReadOnlyList<SyncStepRowViewModel> Steps { get; } = steps;

    public bool HasProblems { get; } = hasProblems;
}

/// <summary>The newest state of one source for one character.</summary>
public sealed class SyncSourceRowViewModel(SyncSourceState state) : ISyncResultRow
{
    public string CharacterId { get; } = state.Latest.CharacterId;

    public string Source { get; } = UiText.SourceName(state.Latest.SourceId);

    public string Status { get; } = UiText.StepStatus(state.Latest.Status, state.Latest.ErrorKind, state.Latest.RetryAt);

    public string LastSuccess { get; } = state.LastSuccessAt is { } at ? UiText.DateTime(at) : UiText.Never;

    public string LastAttempt { get; } = UiText.DateTime(state.Latest.UpdatedAt);

    public string? Detail { get; } = state.Latest.Message;

    public SyncOutcome Outcome { get; } = SyncStepRules.Outcome(state.Latest.Status, state.Latest.RetryAt is not null);

    public bool IsProblem { get; } = SyncRowRules.IsProblem(state.Latest.Status);

    public bool IsFine => !IsProblem;
}

public sealed record SyncSourceGroupViewModel(string Name, IReadOnlyList<SyncSourceRowViewModel> Rows);

/// <summary>One past run in the history.</summary>
public sealed class SyncRunRowViewModel(SyncRunInfo run, DateTimeOffset now)
{
    private readonly SyncProgress _progress = SyncProgress.Of(run.Steps.Select(step => (step.Status, step.RetryAt is not null)));

    public string State => UiText.SyncRunState(running: false, run.FinishedAt, _progress);

    public string Times { get; } = UiText.SyncTimes(run.StartedAt, run.FinishedAt, now);

    public string Counts => UiText.SyncCounts(_progress);
}

/// <summary>Which rows the page marks in the warning colour.</summary>
internal static class SyncRowRules
{
    public static bool IsProblem(SyncStepStatus status)
    {
        return status is SyncStepStatus.Error or SyncStepStatus.AuthorizationMissing or SyncStepStatus.Partial;
    }
}
