using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Colonies;

namespace EveIncomeCockpit.App.Overview;

/// <summary>
/// What needs attention: money waiting for review, sales whose profit is missing from the income, colonies that
/// stopped or stop soon, an old sync and characters whose wealth is incomplete. Warnings first.
/// </summary>
internal static class OverviewHints
{
    private static readonly TimeSpan SoonExpiring = TimeSpan.FromHours(24);
    private static readonly TimeSpan StaleSync = TimeSpan.FromHours(24);

    public static IReadOnlyList<OverviewHint> Of(IncomeReportResult income, IEnumerable<OverviewHint> wealthGaps, ColonyOverview colonies, DateTimeOffset now)
    {
        var hints = new List<OverviewHint>();

        AddSync(hints, income.LastCompleteSync, now);
        AddColonies(hints, colonies, now);
        AddUnassigned(hints, income);
        AddUnknownProfit(hints, income);

        hints.AddRange(wealthGaps);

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

    // The income total leaves these sales out; without a hint it would look complete.
    private static void AddUnknownProfit(List<OverviewHint> hints, IncomeReportResult income)
    {
        if (income.SalesWithUnknownProfit > 0)
        {
            hints.Add(new OverviewHint(UiText.HintUnknownProfit(income.SalesWithUnknownProfit, income.UnknownProfitRevenue), IsWarning: true));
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
