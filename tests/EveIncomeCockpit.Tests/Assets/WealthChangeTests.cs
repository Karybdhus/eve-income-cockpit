using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class WealthChangeTests
{
    private static readonly AssetValue NoAssets = new(0m, 0m, new Dictionary<WealthCategory, decimal>(), 0, 0, 0);

    [Fact]
    public void A_character_first_measured_inside_the_period_counts_only_its_own_change()
    {
        var oldStart = Snapshot("a", -10, 100m);
        var newFirst = Snapshot("b", 2, 5000m);
        WealthSnapshot[] atEnd = [Snapshot("a", 5, 150m), Snapshot("b", 5, 5200m)];

        var change = WealthChange.Of([oldStart], [newFirst, .. atEnd], atEnd);

        Assert.Equal(250m, change.Amount);
        Assert.True(change.FromFirstMeasurement);
    }

    [Fact]
    public void Characters_measured_before_the_period_are_compared_with_their_stand_at_its_start()
    {
        var change = WealthChange.Of([Snapshot("a", -10, 100m)], [], [Snapshot("a", 5, 80m)]);

        Assert.Equal(-20m, change.Amount);
        Assert.False(change.FromFirstMeasurement);
    }

    [Fact]
    public void An_unknown_end_makes_the_change_unknown_not_zero()
    {
        var unknownEnd = new WealthSnapshot("a", AssetSamples.At, null, NoAssets, 0m, 0m);

        Assert.Null(WealthChange.Of([Snapshot("a", -10, 100m)], [], [unknownEnd]).Amount);
    }

    private static WealthSnapshot Snapshot(string characterId, int hours, decimal wallet)
    {
        return new WealthSnapshot(characterId, AssetSamples.At.AddHours(hours), wallet, NoAssets, 0m, 0m);
    }
}
