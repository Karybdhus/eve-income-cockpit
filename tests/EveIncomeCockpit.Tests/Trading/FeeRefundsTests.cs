using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Tests.Trading;

public sealed class FeeRefundsTests
{
    private const long Own = 1;
    private const long Alt = 2;
    private const long Ccp = 1000125;
    private static readonly IReadOnlySet<long> OwnIds = new HashSet<long> { Own, Alt };
    private static readonly DateTimeOffset At = new(2026, 10, 7, 22, 50, 6, TimeSpan.Zero);

    [Fact]
    public void A_gm_transfer_paying_back_exactly_an_earlier_broker_fee_is_a_refund()
    {
        var refunds = FeeRefunds.Find([Entry(1, Own, At, "brokers_fee", -7_143_824_581.01m), Gm(2, Own, At.AddHours(1), 7_143_824_581.01m)], OwnIds);

        Assert.Equal(new FeeRefund(Own, 2, At.AddHours(1), 7_143_824_581.01m), Assert.Single(refunds));
    }

    [Fact]
    public void A_fee_with_its_scc_surcharge_of_the_same_second_is_refunded_as_one()
    {
        var refunds = FeeRefunds.Find(
            [Entry(1, Own, At, "brokers_fee", -100m), Entry(2, Own, At, "market_provider_tax", -20m), Gm(3, Own, At.AddMinutes(5), 120m)], OwnIds);

        Assert.Single(refunds);
    }

    [Fact]
    public void Other_amounts_later_fees_other_characters_and_transfers_between_own_characters_are_no_refunds()
    {
        JournalEntry[] journal =
        [
            Entry(1, Own, At, "brokers_fee", -100m),
            Gm(2, Own, At.AddHours(1), 99m),
            Gm(3, Alt, At.AddHours(1), 100m),
            Gm(4, Own, At.AddHours(1), 100m, firstParty: Alt),
            Gm(5, Own, At.AddSeconds(-1), 100m),
        ];

        Assert.Empty(FeeRefunds.Find(journal, OwnIds));
    }

    [Fact]
    public void Each_fee_is_refunded_only_once()
    {
        var refunds = FeeRefunds.Find([Entry(1, Own, At, "brokers_fee", -100m), Gm(2, Own, At.AddHours(1), 100m), Gm(3, Own, At.AddHours(2), 100m)], OwnIds);

        Assert.Equal(2, Assert.Single(refunds).JournalRefId);
    }

    private static JournalEntry Gm(long id, long owner, DateTimeOffset at, decimal amount, long firstParty = Ccp)
    {
        return Entry(id, owner, at, "gm_cash_transfer", amount) with { FirstPartyId = firstParty, SecondPartyId = owner };
    }

    private static JournalEntry Entry(long id, long owner, DateTimeOffset at, string refType, decimal amount)
    {
        return new JournalEntry(id, owner, at, refType, amount, null, null, null, null, null, refType, null, null, null);
    }
}
