using EveIncomeCockpit.App.Assets;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Colonies;

namespace EveIncomeCockpit.App.Overview;

/// <summary>
/// Loads the overview: income of the period and of the period before it on one load of the books, today's wealth,
/// the colonies and the hints built from them.
/// </summary>
public sealed class OverviewReport(IncomeReport income, WealthReport wealth, ColonyStore colonies, CharacterStore characters, TimeProvider clock) : IPeriodReport<OverviewResult>
{
    public TimeProvider Clock => clock;

    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return income.StoredRange();
    }

    public OverviewResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var previous = period.Previous();
        var results = income.Load(previous is null ? [period] : [period, previous]);
        var wealthSummary = wealth.Summary(period);
        var now = clock.GetUtcNow();
        var colonyOverview = ColonyOverview.Of(colonies.All(), now);

        return new OverviewResult(results[0], previous is null ? null : results[1], wealthSummary,
            OverviewHints.Of(results[0], WealthGapHints.Of(wealthSummary.Current, characters.List()), colonyOverview, now))
        {
            Colonies = colonyOverview,
        };
    }
}
