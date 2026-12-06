using EveIncomeCockpit.Core.Sessions;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Tests.Sessions;

public sealed class SessionResultTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 9, 18, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Start.AddHours(5);

    // The window is half open: a payment exactly at the end belongs to the next session.
    [Fact]
    public void Bounties_of_the_members_inside_the_window_count_net_of_their_tax()
    {
        var session = new ActivitySession(1, "Haven", Start, Start.AddHours(2), [1, 2]);
        var journal = Classified(
            Entry(1, 1, Start.AddMinutes(20), "bounty_prizes", 1_000m),
            Entry(2, 1, Start.AddMinutes(20), "bounty_prize_corporation_tax", -100m),
            Entry(3, 2, Start.AddMinutes(40), "bounty_prizes", 500m),
            Entry(4, 3, Start.AddMinutes(40), "bounty_prizes", 9_999m),
            Entry(5, 1, Start.AddHours(2), "bounty_prizes", 700m),
            Entry(6, 1, Start.AddMinutes(-1), "bounty_prizes", 300m));

        var result = SessionResult.Of(session, journal, Now);

        Assert.Equal(1_400m, result.NetBounties);
        Assert.Equal(2, result.BountyPayments);
        Assert.Equal(TimeSpan.FromHours(2), result.Duration);
        Assert.Equal(700m, result.PerHour);
        Assert.Equal(350m, result.PerCharacterHour);
    }

    [Fact]
    public void A_running_session_counts_until_now_and_without_bounties_is_unknown()
    {
        var session = new ActivitySession(1, "Haven", Start, null, [1]);

        var result = SessionResult.Of(session, [], Now);

        Assert.Equal(TimeSpan.FromHours(5), result.Duration);
        Assert.Null(result.NetBounties);
        Assert.Null(result.PerHour);
    }

    [Fact]
    public void Sessions_of_the_same_character_must_not_overlap()
    {
        var existing = new ActivitySession(1, "Haven", Start, Start.AddHours(2), [1, 2]);

        Assert.Equal(SessionProblem.Overlap, SessionPlan.Check(new ActivitySession(0, "x", Start.AddHours(1), Start.AddHours(3), [2]), [existing], Now));
        Assert.Null(SessionPlan.Check(new ActivitySession(0, "x", Start.AddHours(2), Start.AddHours(3), [2]), [existing], Now));
        Assert.Null(SessionPlan.Check(new ActivitySession(0, "x", Start.AddHours(1), Start.AddHours(3), [3]), [existing], Now));
        Assert.Equal(SessionProblem.NoCharacters, SessionPlan.Check(new ActivitySession(0, "x", Start, null, []), [], Now));
        Assert.Equal(SessionProblem.InvalidWindow, SessionPlan.Check(new ActivitySession(0, "x", Start, Start, [1]), [], Now));
        Assert.Equal(SessionProblem.InvalidWindow, SessionPlan.Check(new ActivitySession(0, "x", Start, Now.AddHours(1), [1]), [], Now));
    }

    private static List<(JournalEntry, JournalClassification)> Classified(params JournalEntry[] entries)
    {
        var own = new HashSet<long> { 1, 2, 3 };

        return entries.Select(entry => (entry, JournalClassifier.Classify(entry, own))).ToList();
    }

    private static JournalEntry Entry(long id, long owner, DateTimeOffset at, string refType, decimal amount)
    {
        return new JournalEntry(id, owner, at, refType, amount, null, null, null, null, null, "synthetic", null, null, null);
    }
}
