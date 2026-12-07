using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.Tests.Industry;

public sealed class BlueprintEfficiencyTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_copy_seen_only_after_the_job_keeps_its_me()
    {
        Assert.Equal(10, BlueprintEfficiency.MaterialAt([Sighting(10, copy: true, Start.AddDays(2))], Start, []));
    }

    [Fact]
    public void An_original_uses_its_last_sighting_before_the_job()
    {
        var sightings = new[] { Sighting(5, copy: false, Start.AddDays(-5)), Sighting(8, copy: false, Start.AddDays(-1)), Sighting(10, copy: false, Start.AddDays(1)) };

        Assert.Equal(8, BlueprintEfficiency.MaterialAt(sightings, Start, []));
    }

    [Fact]
    public void An_original_researched_between_job_and_first_sighting_is_unknown_never_zero()
    {
        var sightings = new[] { Sighting(10, copy: false, Start.AddDays(3)) };

        Assert.Null(BlueprintEfficiency.MaterialAt(sightings, Start, [Start.AddDays(1)]));
        Assert.Equal(10, BlueprintEfficiency.MaterialAt(sightings, Start, [Start.AddDays(-1)]));
    }

    [Fact]
    public void A_blueprint_never_seen_counts_as_me_zero_like_a_dropped_copy()
    {
        Assert.Equal(0, BlueprintEfficiency.MaterialAt([], Start, []));
    }

    private static EfficiencySighting Sighting(int me, bool copy, DateTimeOffset seen)
    {
        return new EfficiencySighting(1, me, 0, copy, seen, seen);
    }
}
