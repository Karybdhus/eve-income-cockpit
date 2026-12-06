using EveIncomeCockpit.Core.Colonies;

namespace EveIncomeCockpit.Tests.Colonies;

public sealed class ColonyOverviewTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_colony_with_one_running_extractor_is_extracting_until_its_earliest_end()
    {
        var colony = Colony(1, Extractor(1, Now.AddHours(30)), Extractor(2, Now.AddHours(5)), Extractor(3, Now.AddHours(-1)));

        var status = ColonyStatus.Of(colony, Now);

        Assert.Equal(ColonyState.Extracting, status.State);
        Assert.Equal(2, status.Running);
        Assert.Equal(1, status.Expired);
        Assert.Equal(Now.AddHours(5), status.NextExpiry);
    }

    // An extractor that was never started has no expiry and produces nothing, so it counts as expired.
    [Fact]
    public void Only_ended_or_never_started_extractors_make_the_colony_expired()
    {
        var status = ColonyStatus.Of(Colony(1, Extractor(1, Now.AddMinutes(-5)), Extractor(2, null)), Now);

        Assert.Equal(ColonyState.Expired, status.State);
        Assert.Equal(2, status.Expired);
        Assert.Null(status.NextExpiry);
    }

    [Fact]
    public void A_factory_planet_without_extractors_has_no_extraction_state()
    {
        var factory = new ColonyPin(9, 2473, null, 126, null, []);

        Assert.Equal(ColonyState.NoExtractor, ColonyStatus.Of(Colony(1, factory), Now).State);
    }

    [Fact]
    public void The_overview_lists_expired_colonies_first_and_sums_the_stored_goods_by_type()
    {
        var storage = new ColonyPin(10, 2541, null, null, null, [new PinContent(2393, 400), new PinContent(2396, 50)]);
        var launchpad = new ColonyPin(11, 2544, null, null, null, [new PinContent(2393, 100)]);
        var running = Colony(1, Extractor(1, Now.AddHours(10)), storage);
        var expired = Colony(2, Extractor(2, Now.AddHours(-2)), launchpad);

        var overview = ColonyOverview.Of([running, expired], Now);

        Assert.Equal([2L, 1L], overview.Colonies.Select(status => status.Colony.PlanetId));
        Assert.Equal(1, overview.RunningExtractors);
        Assert.Equal(1, overview.ExpiredExtractors);
        Assert.Equal(Now.AddHours(10), overview.NextExpiry);
        Assert.Equal(500, overview.StoredByType[2393]);
        Assert.Equal(50, overview.StoredByType[2396]);
    }

    private static Colony Colony(long planetId, params ColonyPin[] pins)
    {
        return new Colony(1, planetId, 30000142, "barren", 4, Now.AddHours(-3), pins);
    }

    private static ColonyPin Extractor(long pinId, DateTimeOffset? expiry)
    {
        return new ColonyPin(pinId, 2848, 2268, null, expiry, []);
    }
}
