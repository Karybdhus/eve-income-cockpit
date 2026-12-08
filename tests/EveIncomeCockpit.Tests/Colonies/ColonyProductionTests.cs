using EveIncomeCockpit.Core.Colonies;

namespace EveIncomeCockpit.Tests.Colonies;

public sealed class ColonyProductionTests
{
    private const int Aqueous = 2268;
    private const int Water = 3645;
    private const int Bacteria = 2393;

    private static readonly DateTimeOffset Update = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    // Aqueous liquids to water: 3,000 in, 20 out per half hour.
    private static readonly PlanetSchematic WaterRecipe = new(121, TimeSpan.FromMinutes(30), [new SchematicItem(Aqueous, 3000)], new SchematicItem(Water, 20));

    private static readonly Dictionary<int, PlanetSchematic> Recipes = new() { [121] = WaterRecipe };

    [Fact]
    public void A_factory_runs_when_its_last_cycle_had_not_ended_at_the_update()
    {
        var colony = Colony([Factory(1, Update.AddMinutes(-29)), Factory(2, Update.AddMinutes(-31)), Factory(3, null)]);

        var production = ColonyProduction.Of(colony, Recipes);

        var line = Assert.Single(production.Lines);
        Assert.Equal((Water, 3, 1, 2), (line.OutputTypeId, line.Count, line.Running, line.Idle));
        Assert.Equal(40m, line.OutputPerHour);
    }

    // Colonies stored before cycle starts were kept have no state yet: unknown, not idle.
    [Fact]
    public void Without_cycle_data_the_factory_state_stays_unknown()
    {
        var unknown = Colony([Factory(1, Update.AddMinutes(-5))]) with { CyclesKnown = false };

        var production = ColonyProduction.Of(unknown, Recipes);

        Assert.Null(Assert.Single(production.Lines).Running);
        Assert.False(production.SuppliedAt(Update));
    }

    [Fact]
    public void Stored_inputs_last_as_long_as_the_running_factories_use_them()
    {
        var colony = Colony([Factory(1, Update.AddMinutes(-1)), Storage((Aqueous, 12_000))]);

        var production = ColonyProduction.Of(colony, Recipes);

        Assert.Equal(Update.AddHours(2), production.SuppliedUntil);
        Assert.Equal(Aqueous, production.ShortestInputTypeId);
        Assert.True(production.SuppliedAt(Update.AddHours(1)));
        Assert.False(production.SuppliedAt(Update.AddHours(2)));
    }

    [Fact]
    public void A_running_extractor_stretches_the_stock_until_it_ends()
    {
        var extractor = new ColonyPin(9, 2848, Aqueous, null, Update.AddHours(1), [])
        {
            Extraction = new ExtractorRate(TimeSpan.FromMinutes(30), 1500),
        };
        var colony = Colony([Factory(1, Update.AddMinutes(-1)), extractor, Storage((Aqueous, 6_000))]);

        var production = ColonyProduction.Of(colony, Recipes);

        // First hour: 6,000 - 3,000 = 3,000 left; then 6,000 per hour use it up in half an hour.
        Assert.Equal(Update.AddHours(1.5), production.SuppliedUntil);
    }

    [Fact]
    public void Inputs_made_faster_than_used_do_not_limit_and_an_extraction_surplus_is_stored()
    {
        var bacteria = new PlanetSchematic(131, TimeSpan.FromHours(1), [new SchematicItem(Water, 10)], new SchematicItem(Bacteria, 5));
        var recipes = new Dictionary<int, PlanetSchematic> { [121] = WaterRecipe, [131] = bacteria };
        var extractor = new ColonyPin(9, 2848, Aqueous, null, Update.AddDays(3), []) { Extraction = new ExtractorRate(TimeSpan.FromMinutes(30), 4000) };
        var colony = Colony([Factory(1, Update.AddMinutes(-1)), Factory(2, Update.AddMinutes(-1), 131), extractor]);

        var production = ColonyProduction.Of(colony, recipes);

        // Water is made at 40 per hour and used at 10. Aqueous liquids come at 8,000 per hour for 6,000 used: the
        // 2,000 surplus of 72 hours feeds the factory another 24 hours after the extractor ends.
        Assert.Equal(Update.AddDays(4), production.SuppliedUntil);
        Assert.Equal(Aqueous, production.ShortestInputTypeId);
        Assert.Equal(2, production.Running);
    }

    [Fact]
    public void A_recipe_the_app_does_not_know_is_listed_without_output()
    {
        var colony = Colony([Factory(1, Update.AddMinutes(-1), schematic: 999)]);

        var line = Assert.Single(ColonyProduction.Of(colony, Recipes).Lines);

        Assert.Equal((999, (int?)null, 0, (decimal?)null), (line.SchematicId, line.OutputTypeId, line.Running, line.OutputPerHour));
    }

    private static Colony Colony(IReadOnlyList<ColonyPin> pins)
    {
        return new Colony(1, 40009077, 30000142, "barren", 4, Update, pins);
    }

    private static ColonyPin Factory(long pinId, DateTimeOffset? lastCycleStart, int schematic = 121)
    {
        return new ColonyPin(pinId, 2473, null, schematic, null, []) { LastCycleStart = lastCycleStart };
    }

    private static ColonyPin Storage(params (int TypeId, long Amount)[] contents)
    {
        return new ColonyPin(50, 2541, null, null, null, contents.Select(item => new PinContent(item.TypeId, item.Amount)).ToList());
    }
}
