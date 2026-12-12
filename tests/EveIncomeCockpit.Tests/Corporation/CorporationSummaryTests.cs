using EveIncomeCockpit.Core.Corporation;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Tests.Corporation;

public sealed class CorporationSummaryTests
{
    private const long Corp = 98000001;
    private static readonly DateTimeOffset Day = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
    private static readonly ReportingPeriod Period = new(Day.AddDays(-5), Day.AddDays(1));

    [Fact]
    public void Transfers_between_own_divisions_neither_earn_nor_spend()
    {
        var entries = new[]
        {
            Entry(1, Day, "player_donation", 500m, 90000001, Corp),
            Entry(2, Day, "corporation_account_withdrawal", -200m, Corp, Corp),
            Entry(3, Day, "corporation_account_withdrawal", 200m, Corp, Corp),
            Entry(4, Day.AddDays(-1), "contract_price_payment_corp", -120m, Corp, 90000002),
            Entry(5, Day.AddDays(-30), "player_donation", 999m, 90000001, Corp),
        };

        var summary = CorporationSummary.Of(entries, Period, TimeZoneInfo.Utc);

        Assert.Equal(500m, summary.Incoming);
        Assert.Equal(-120m, summary.Outgoing);
        Assert.Equal(380m, summary.Net);
        Assert.Equal(200m, summary.Internal);
        Assert.Equal(["player_donation", "contract_price_payment_corp"], summary.ByRefType.Select(row => row.RefType));
        Assert.Equal([-120m, 500m], summary.Slots.Select(slot => slot.Net));
    }

    [Fact]
    public void A_period_without_entries_is_unknown_not_zero()
    {
        var summary = CorporationSummary.Of([], Period, TimeZoneInfo.Utc);

        Assert.Null(summary.Incoming);
        Assert.Null(summary.Net);
    }

    private static CorporationJournalEntry Entry(long id, DateTimeOffset at, string refType, decimal amount, long first, long second)
    {
        return new CorporationJournalEntry(id, Corp, 1, at, refType, amount, first, second, "synthetic");
    }
}
