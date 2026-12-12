using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Ratting;

namespace EveIncomeCockpit.Tests.Ratting;

public sealed class RattingRulesTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 23, 30, 0, TimeSpan.Zero);

    [Fact]
    public void A_bounty_reason_lists_the_npc_types_and_counts()
    {
        Assert.Equal([new NpcKill(23450, 2), new NpcKill(11923, 1)], BountyKills.Parse("23450: 2,11923: 1"));
        Assert.Equal([new NpcKill(11921, 1)], BountyKills.Parse("11921: 1, broken, 5: 0, : 3"));
        Assert.Empty(BountyKills.Parse(null));
    }

    // 23:30 UTC on 1 Dec is already 2 Dec in Berlin: days follow the user's time zone.
    [Fact]
    public void The_balance_nets_bounty_tax_and_groups_days_in_local_time()
    {
        var berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        var balance = RattingBalance.Of(
        [
            new RattingIncome(Day, RattingIncomeKind.Bounty, 1_000m),
            new RattingIncome(Day, RattingIncomeKind.BountyTax, -100m),
            new RattingIncome(Day.AddHours(-12), RattingIncomeKind.Ess, 300m),
            new RattingIncome(Day, RattingIncomeKind.Loot, 50m),
        ], berlin);

        Assert.Equal(900m, balance.NetBounties);
        Assert.Equal(1_250m, balance.Total);
        Assert.Equal([new RattingSlot(new DateTime(2026, 12, 1), 0m, 300m, 0m), new RattingSlot(new DateTime(2026, 12, 2), 900m, 0m, 50m)], balance.Slots);
    }

    // The journal pays a bounty net of corporation tax and names the withheld tax; gross and tax add up to the payment.
    [Fact]
    public void A_bounty_with_withheld_tax_splits_into_gross_and_tax()
    {
        var incomes = RattingIncome.FromJournal(Day, RattingIncomeKind.Bounty, 900m, 100m).ToList();

        Assert.Equal([new RattingIncome(Day, RattingIncomeKind.Bounty, 1_000m), new RattingIncome(Day, RattingIncomeKind.BountyTax, -100m)], incomes);
        Assert.Equal([new RattingIncome(Day, RattingIncomeKind.Ess, 300m)], RattingIncome.FromJournal(Day, RattingIncomeKind.Ess, 300m, 30m));
        Assert.Equal([new RattingIncome(Day, RattingIncomeKind.Bounty, 900m)], RattingIncome.FromJournal(Day, RattingIncomeKind.Bounty, 900m, null));
    }

    [Theory]
    [InlineData("Asteroid Angel Cartel Commander Battleship", NpcRank.Commander)]
    [InlineData("Asteroid Guristas Officer", NpcRank.Officer)]
    [InlineData("Deadspace Overseer", NpcRank.Overseer)]
    [InlineData("Asteroid Rogue Drone Dreadnought", NpcRank.Capital)]
    [InlineData("Asteroid Sansha's Nation Titan", NpcRank.Capital)]
    public void Npc_ranks_come_from_the_group_name(string groupName, NpcRank rank)
    {
        Assert.Equal(rank, RattingHighlights.RankOf(groupName));
    }

    [Fact]
    public void Ordinary_npcs_have_no_rank()
    {
        Assert.Null(RattingHighlights.RankOf("Asteroid Angel Cartel Battleship"));
        Assert.Null(RattingHighlights.RankOf(null));
    }

    [Fact]
    public void Special_drops_are_rare_meta_groups_or_worth_fifty_million()
    {
        var faction = new ItemType(1, 53, 7, EveIds.MetaGroupFaction, "Faction gun", "Fraktionsgeschütz");
        var plain = faction with { MetaGroupId = null };

        Assert.True(RattingHighlights.IsSpecialDrop(faction, 1_000m));
        Assert.True(RattingHighlights.IsSpecialDrop(plain, 50_000_000m));
        Assert.True(RattingHighlights.IsSpecialDrop(null, 60_000_000m));
        Assert.False(RattingHighlights.IsSpecialDrop(plain, 49_999_999m));
        Assert.False(RattingHighlights.IsSpecialDrop(plain, null));
    }
}
