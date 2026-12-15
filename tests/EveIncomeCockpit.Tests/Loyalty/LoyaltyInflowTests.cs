using EveIncomeCockpit.Core.Loyalty;

namespace EveIncomeCockpit.Tests.Loyalty;

public sealed class LoyaltyInflowTests
{
    private const long Other = 1000180;
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    // First read 1,000 (starting point), then 4,000 (+3,000), then 2,500 (spent), then 3,500 (+1,000).
    [Fact]
    public void Rises_count_as_received_spending_counts_nothing_and_the_first_read_is_the_start()
    {
        var snapshots = new[]
        {
            Read(1, 0, 1_000), Read(1, 1, 4_000), Read(1, 2, 2_500), Read(1, 3, 3_500),
        };

        var receipts = LoyaltyInflow.Of(snapshots, LoyaltyInflow.Concord);

        Assert.Equal([new LoyaltyReceipt(1, Start.AddHours(1), 3_000), new LoyaltyReceipt(1, Start.AddHours(3), 1_000)], receipts);
        Assert.Equal(3_500, LoyaltyInflow.CurrentBalance(snapshots, LoyaltyInflow.Concord));
    }

    [Fact]
    public void A_corporation_missing_from_a_read_has_no_points_and_characters_count_apart()
    {
        var snapshots = new[]
        {
            new LoyaltySnapshot(1, Start, new Dictionary<long, long> { [Other] = 50 }),
            Read(1, 1, 700),
            Read(2, 0, 9_000),
            Read(2, 2, 9_400),
        };

        var receipts = LoyaltyInflow.Of(snapshots, LoyaltyInflow.Concord);

        Assert.Equal([700L, 400L], receipts.Select(receipt => receipt.Points));
        Assert.Equal(10_100, LoyaltyInflow.CurrentBalance(snapshots, LoyaltyInflow.Concord));
        Assert.Empty(LoyaltyInflow.Of(snapshots, Other));
    }

    // 10,000 -> 6,000 with a 20,000 LP purchase in between: 16,000 received. 6,000 -> 5,000 without one: 1,000 unassigned.
    [Fact]
    public void Points_spent_in_the_store_count_as_received_and_an_unexplained_drop_stays_unassigned()
    {
        var snapshots = new[] { Read(1, 0, 10_000), Read(1, 2, 6_000), Read(1, 4, 5_000) };
        var offer = new LoyaltyOffer(LoyaltyInflow.Concord, 1, 501, 1, 20_000, 0m, []);
        var purchases = new[] { new StorePurchase(1, Start.AddHours(1), offer, 1, null) };

        var movements = LoyaltyInflow.Movements(snapshots, purchases);

        Assert.Equal(
            [new LoyaltyMovement(1, LoyaltyInflow.Concord, Start.AddHours(2), 16_000, 20_000, 0), new LoyaltyMovement(1, LoyaltyInflow.Concord, Start.AddHours(4), 0, 0, 1_000)],
            movements);
        Assert.Equal([16_000L], LoyaltyInflow.Of(snapshots, LoyaltyInflow.Concord, purchases).Select(receipt => receipt.Points));
    }

    private static LoyaltySnapshot Read(long character, int hours, long concord)
    {
        return new LoyaltySnapshot(character, Start.AddHours(hours), new Dictionary<long, long> { [LoyaltyInflow.Concord] = concord });
    }
}
