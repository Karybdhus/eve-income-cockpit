using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Tests.Income;

public sealed class JournalCoverageTests
{
    private static readonly DateTimeOffset FirstStart = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LaterStart = new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_period_after_every_journal_start_is_covered()
    {
        var period = new ReportingPeriod(LaterStart, LaterStart.AddDays(1));

        Assert.True(JournalCoverage.Covers(period, [FirstStart, LaterStart]));
    }

    [Fact]
    public void A_period_that_starts_before_one_character_journal_is_not_covered()
    {
        var period = new ReportingPeriod(LaterStart.AddDays(-1), LaterStart.AddDays(1));

        Assert.False(JournalCoverage.Covers(period, [FirstStart, LaterStart]));
    }

    [Fact]
    public void Without_any_journal_nothing_is_covered()
    {
        var period = new ReportingPeriod(LaterStart, LaterStart.AddDays(1));

        Assert.False(JournalCoverage.Covers(period, []));
    }
}
