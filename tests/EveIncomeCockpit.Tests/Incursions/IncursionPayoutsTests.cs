using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Incursions;
using EveIncomeCockpit.Core.Wallet;

using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Incursions;

public sealed class IncursionPayoutsTests
{
    private const long PlayerCorporation = 98000001;
    private static readonly DateTimeOffset At = new(2026, 12, 1, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Only_a_corporate_reward_from_concord_is_an_incursion_payout()
    {
        var concord = Booked(1, 1, At, IncursionRewards.PayoutRefType, 10_395_000m, IncursionRewards.Concord);
        var project = Booked(2, 1, At, IncursionRewards.PayoutRefType, 10_395_000m, PlayerCorporation);

        Assert.Equal(JournalCategory.IncursionPayout, JournalClassifier.Classify(concord, Own).Category);
        Assert.Equal(IncomeCategory.Incursions, Shares(concord, JournalClassifier.Classify(concord, Own)).Single().Category);
        Assert.Equal(JournalCategory.NpcReward, JournalClassifier.Classify(project, Own).Category);
        Assert.Equal(IncomeCategory.Misc, Shares(project, JournalClassifier.Classify(project, Own)).Single().Category);
    }

    // SRP or a corporation project pays the same reference type: its tax is no incursion tax and its payout no incursion.
    [Fact]
    public void A_tax_belongs_to_the_closest_concord_payout_of_the_same_character_within_a_minute()
    {
        var journal = new[]
        {
            Booked(1, 1, At, IncursionRewards.PayoutRefType, 18_200_000m, IncursionRewards.Concord),
            Booked(2, 1, At, IncursionRewards.TaxRefType, -1_820_000m),
            Booked(3, 2, At, IncursionRewards.PayoutRefType, 18_200_000m, IncursionRewards.Concord),
            Booked(4, 1, At.AddMinutes(20), IncursionRewards.PayoutRefType, 31_500_000m, IncursionRewards.Concord),
            Booked(5, 2, At.AddHours(2), IncursionRewards.PayoutRefType, 50_000_000m, PlayerCorporation),
            Booked(6, 2, At.AddHours(2), IncursionRewards.TaxRefType, -5_000_000m),
        };

        var payouts = IncursionPayouts.Of(journal);

        Assert.Equal(3, payouts.Count);
        Assert.Equal(16_380_000m, payouts.Single(payout => payout.CharacterId == 1 && payout.At == At).Net);
        Assert.Equal(18_200_000m, payouts.Single(payout => payout.CharacterId == 2).Net);
        Assert.Equal(0m, payouts.Single(payout => payout.At == At.AddMinutes(20)).Tax);
        Assert.Equal([(1L, 2L)], IncursionTaxes.Paired(journal));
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

    private static IReadOnlyList<Core.Contracts.IncomeShare> Shares(JournalEntry entry, JournalClassification classification)
    {
        return WalletIncome.SharesOf(entry, classification);
    }

    private static JournalEntry Booked(long id, long owner, DateTimeOffset at, string refType, decimal amount, long? firstParty = null)
    {
        return Entry(refType, amount, id, owner, firstParty) with { Date = at };
    }
}
