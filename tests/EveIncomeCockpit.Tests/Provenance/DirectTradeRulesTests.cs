using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Tests.Provenance;

public sealed class DirectTradeRulesTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_smaller_change_on_both_sides_moved_and_one_sided_changes_did_not()
    {
        var first = Bracket(before: new() { [34] = 10, [35] = 5, [36] = 1 }, after: new() { [34] = 4, [35] = 5 });
        var second = Bracket(before: new() { [35] = 2 }, after: new() { [34] = 8, [35] = 0, [37] = 3 });

        var moves = DirectTradeMoves.Between(1, first, 2, second, At);

        Assert.Equal([new ItemMove(1, 2, 34, 6, At)], moves);
    }

    [Fact]
    public void A_move_can_go_either_way()
    {
        var first = Bracket(before: new(), after: new() { [34] = 3 });
        var second = Bracket(before: new() { [34] = 3 }, after: new());

        Assert.Equal([new ItemMove(2, 1, 34, 3, At)], DirectTradeMoves.Between(1, first, 2, second, At));
    }

    [Fact]
    public void Paid_isk_buys_only_the_first_measurement_after_it_and_splits_by_value()
    {
        var drops = new[]
        {
            new DropCandidate(1, 2, At.AddHours(1)),
            new DropCandidate(2, 1, At.AddHours(1)),
            new DropCandidate(3, 1, At.AddHours(2)),
            new DropCandidate(4, 1, At.AddHours(-1)),
        };
        var values = new Dictionary<int, decimal> { [1] = 100m, [2] = 300m, [3] = 50m, [4] = 50m };

        var prices = DropPricing.Of(drops, [(At, 1000m)], typeId => values[typeId]);

        Assert.Equal(2, prices.Count);
        Assert.Equal(400m, prices[(1, At.AddHours(1))]);
        Assert.Equal(600m, prices[(2, At.AddHours(1))]);
    }

    [Fact]
    public void Rises_of_types_the_traders_already_had_on_the_market_are_no_gifts()
    {
        var rises = new[] { new DropCandidate(1, 1, At), new DropCandidate(2, 1, At), new DropCandidate(3, 1, At) };
        var firstActivity = new Dictionary<int, DateTimeOffset> { [1] = At.AddDays(-1), [2] = At.AddDays(1) };

        var kept = UntradedGoods.Keep(rises, firstActivity);

        Assert.Equal([2, 3], kept.Select(rise => rise.TypeId));
    }

    private static StockBracket Bracket(Dictionary<int, long> before, Dictionary<int, long> after)
    {
        return new StockBracket(At.AddHours(-1), before, At.AddHours(1), after);
    }
}
