using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Tests.Provenance;

public sealed class AutoDropsTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Detected_drops_count_without_a_decision_unless_rejected()
    {
        var kept = new DropCandidate(1, 1, Day);
        var rejected = new DropCandidate(2, 1, Day);
        var decisions = Decisions((rejected, false));

        Assert.Equal([kept], AutoDrops.Of([kept, rejected], decisions));
        Assert.Equal([rejected], AutoDrops.Rejected([kept, rejected], decisions));
        Assert.Empty(AutoDrops.Rejected([kept], decisions));
    }

    [Fact]
    public void A_hand_confirmation_without_detection_is_no_drop()
    {
        var earlier = new DropCandidate(3, 2, Day);

        Assert.Empty(AutoDrops.Of([], Decisions((earlier, true))));
    }

    [Fact]
    public void A_restored_drop_counts_once()
    {
        var drop = new DropCandidate(4, 1, Day);

        Assert.Single(AutoDrops.Of([drop], Decisions((drop, true))));
    }

    private static Dictionary<(int TypeId, DateTimeOffset FirstSeen), (DropCandidate Candidate, bool Confirmed)> Decisions(
        params (DropCandidate Candidate, bool Confirmed)[] decisions)
    {
        return decisions.ToDictionary(decision => (decision.Candidate.TypeId, decision.Candidate.FirstSeen));
    }
}
