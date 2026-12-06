using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;

namespace EveIncomeCockpit.App.Overview;

/// <summary>
/// What needs attention: money waiting for review, colonies that stopped or stop soon, an old sync and characters
/// whose wealth is incomplete. Warnings first.
/// </summary>
internal static class OverviewHints
{
    private static readonly TimeSpan SoonExpiring = TimeSpan.FromHours(24);
    private static readonly TimeSpan StaleSync = TimeSpan.FromHours(24);

    public static IReadOnlyList<OverviewHint> Of(IncomeReportResult income, WealthTotal wealth, ColonyOverview colonies, DateTimeOffset now)
    {
        var hints = new List<OverviewHint>();

        AddSync(hints, income.LastCompleteSync, now);
        AddColonies(hints, colonies, now);
        AddUnassigned(hints, income);

        if (wealth.IncompleteCharacters.Count > 0)
        {
            hints.Add(new OverviewHint(UiText.HintIncompleteWealth(wealth.IncompleteCharacters.Count), IsWarning: false));
        }

        return hints.OrderByDescending(hint => hint.IsWarning).ToList();
    }

    private static void AddSync(List<OverviewHint> hints, DateTimeOffset? lastSync, DateTimeOffset now)
    {
        if (lastSync is null || now - lastSync.Value > StaleSync)
        {
            hints.Add(new OverviewHint(UiText.HintStaleSync(lastSync), IsWarning: true));
        }
    }

    private static void AddColonies(List<OverviewHint> hints, ColonyOverview colonies, DateTimeOffset now)
    {
        var expired = colonies.Colonies.Count(status => status.State == ColonyState.Expired);

        if (expired > 0)
        {
            hints.Add(new OverviewHint(UiText.HintExpiredColonies(expired), IsWarning: true));
        }

        if (colonies.NextExpiry is { } next && next - now <= SoonExpiring)
        {
            hints.Add(new OverviewHint(UiText.HintExtractorEndsSoon(next - now), IsWarning: false));
        }
    }

    private static void AddUnassigned(List<OverviewHint> hints, IncomeReportResult income)
    {
        var payments = income.Entries.Count(entry => entry.IsOpen);

        if (payments > 0)
        {
            hints.Add(new OverviewHint(UiText.HintUnassigned(income.Summary.Unassigned, payments), IsWarning: false));
        }
    }
}
