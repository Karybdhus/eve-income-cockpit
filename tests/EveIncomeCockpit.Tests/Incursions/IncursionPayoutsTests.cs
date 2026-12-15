using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Incursions;
using EveIncomeCockpit.Core.Wallet;

using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Incursions;

public sealed class IncursionPayoutsTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Payout_and_tax_count_as_incursion_income_net_of_tax_not_as_miscellaneous()
    {
        var payout = Entry(IncursionRewards.PayoutRefType, 10_395_000m);
        var tax = Entry(IncursionRewards.TaxRefType, -1_039_500m, id: 2);

        var shares = new[] { payout, tax }.SelectMany(entry => WalletIncome.SharesOf(entry, JournalClassifier.Classify(entry, Own))).ToList();

        Assert.All(shares, share => Assert.Equal(IncomeCategory.Incursions, share.Category));
        Assert.Equal(9_355_500m, shares.Sum(share => share.Amount));
    }

    [Fact]
    public void A_tax_belongs_to_the_closest_payout_of_the_same_character_within_a_minute()
    {
        var payouts = IncursionPayouts.Of(Classified(
            Booked(1, 1, At, IncursionRewards.PayoutRefType, 18_200_000m),
            Booked(2, 1, At, IncursionRewards.TaxRefType, -1_820_000m),
            Booked(3, 2, At, IncursionRewards.PayoutRefType, 18_200_000m),
            Booked(4, 1, At.AddMinutes(20), IncursionRewards.PayoutRefType, 31_500_000m)));

        Assert.Equal(3, payouts.Count);
        Assert.Equal(16_380_000m, payouts.Single(payout => payout.CharacterId == 1 && payout.At == At).Net);
        Assert.Equal(18_200_000m, payouts.Single(payout => payout.CharacterId == 2).Net);
        Assert.Equal(0m, payouts.Single(payout => payout.At == At.AddMinutes(20)).Tax);
    }

    [Fact]
    public void A_tax_without_its_payout_still_counts_but_names_no_gross_and_no_site()
    {
        var lonely = IncursionPayouts.Of(Classified(Booked(1, 1, At, IncursionRewards.TaxRefType, -350_000m))).Single();

        Assert.Null(lonely.Gross);
        Assert.Null(lonely.Site);
        Assert.Equal(-350_000m, lonely.Net);
    }

    [Theory]
    [InlineData(3_500_000, IncursionSiteKind.Staging, IncursionSpace.HighSec)]
    [InlineData(9_615_375, IncursionSiteKind.Vanguard, IncursionSpace.HighSec)]
    [InlineData(15_379_000, IncursionSiteKind.Assault, IncursionSpace.HighSec)]
    [InlineData(31_500_000, IncursionSiteKind.Headquarters, IncursionSpace.HighSec)]
    [InlineData(63_000_000, IncursionSiteKind.Mothership, IncursionSpace.HighSec)]
    [InlineData(12_674_000, IncursionSiteKind.Vanguard, IncursionSpace.LowOrNullSec)]
    [InlineData(90_000_000, IncursionSiteKind.Mothership, IncursionSpace.LowOrNullSec)]
    public void A_known_gross_amount_names_its_site(int gross, IncursionSiteKind kind, IncursionSpace space)
    {
        Assert.Equal(new IncursionSite(kind, space), IncursionSites.Match(gross));
    }

    // Close is not enough: any other amount stays without a site type, it is never guessed.
    [Theory]
    [InlineData(10_394_999)]
    [InlineData(10_000_000)]
    [InlineData(1)]
    public void Any_other_amount_has_no_site(int gross)
    {
        Assert.Null(IncursionSites.Match(gross));
    }

    private static IEnumerable<(JournalEntry, JournalClassification)> Classified(params JournalEntry[] entries)
    {
        return entries.Select(entry => (entry, JournalClassifier.Classify(entry, Own)));
    }

    private static JournalEntry Booked(long id, long owner, DateTimeOffset at, string refType, decimal amount)
    {
        return Entry(refType, amount, id, owner) with { Date = at };
    }
}
