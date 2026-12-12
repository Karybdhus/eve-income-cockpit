using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Overview;

/// <summary>
/// The overview of one period: its income beside the period before it (null for "all time"), today's wealth and its
/// change in the period, the colonies' state and what needs the player's attention.
/// </summary>
public sealed record OverviewResult(
    IncomeReportResult Income,
    IncomeReportResult? Previous,
    WealthTotal Wealth,
    WealthChange WealthChange,
    IReadOnlyList<OverviewHint> Hints)
{
    public bool HasIncome => Income.Entries.Count > 0;

    public bool HasPrevious => Previous is { Entries.Count: > 0 };

    public IReadOnlyList<CategoryComparison> Categories => CategoryComparison.Of(Income.Summary, HasPrevious ? Previous!.Summary : null);

    public ColonyOverview? Colonies { get; init; }
}

/// <summary>One note on the overview; a warning asks the player to act. A target opens the page where it is fixed.</summary>
public sealed record OverviewHint(string Text, bool IsWarning, HintTarget Target = HintTarget.None)
{
    public bool HasTarget => Target != HintTarget.None;

    public string TargetLabel => Target switch
    {
        HintTarget.Characters => UiText.OpenCharacters,
        HintTarget.Sync => UiText.OpenSyncPage,
        _ => "",
    };
}

/// <summary>The page a hint leads to.</summary>
public enum HintTarget
{
    None,
    Characters,
    Sync,
}
