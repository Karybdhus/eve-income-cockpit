namespace EveIncomeCockpit.Core.Colonies;

/// <summary>
/// What a colony's factories made at its last update and how long their stock lasts. A factory runs when its last
/// cycle had not ended at the update; the game does not report later changes, so everything after the update is an
/// estimate from the recipes, the stored inputs and the extractors still running.
/// </summary>
public sealed record ColonyProduction(IReadOnlyList<FactoryLine> Lines, DateTimeOffset? SuppliedUntil, int? ShortestInputTypeId)
{
    public static ColonyProduction None { get; } = new([], null, null);

    public int Factories => Lines.Sum(line => line.Count);

    public int Running => Lines.Sum(line => line.Running ?? 0);

    /// <summary>Whether the running factories still have inputs at the given moment, by the estimate.</summary>
    public bool SuppliedAt(DateTimeOffset moment)
    {
        return Running > 0 && (SuppliedUntil is null || SuppliedUntil > moment);
    }

    public static ColonyProduction Of(Colony colony, IReadOnlyDictionary<int, PlanetSchematic> schematics)
    {
        ArgumentNullException.ThrowIfNull(colony);
        ArgumentNullException.ThrowIfNull(schematics);

        var factories = colony.Pins.Where(pin => pin.IsFactory).ToList();

        if (factories.Count == 0)
        {
            return None;
        }

        var running = colony.CyclesKnown
            ? factories.Where(pin => IsRunning(pin, colony.LastUpdate, schematics)).ToList()
            : [];
        var lines = LinesOf(colony, factories, running, schematics);
        var (until, shortest) = ColonySupply.Estimate(colony, running.Select(pin => schematics[pin.SchematicId!.Value]).ToList());

        return new ColonyProduction(lines, until, shortest);
    }

    // A cycle that had not ended at the update was running; a finished one restarts at once when inputs are there,
    // so an older start means the factory stood still.
    private static bool IsRunning(ColonyPin pin, DateTimeOffset update, IReadOnlyDictionary<int, PlanetSchematic> schematics)
    {
        return pin.LastCycleStart is { } start
            && schematics.TryGetValue(pin.SchematicId!.Value, out var schematic)
            && start + schematic.CycleTime > update;
    }

    private static List<FactoryLine> LinesOf(Colony colony, List<ColonyPin> factories, List<ColonyPin> running, IReadOnlyDictionary<int, PlanetSchematic> schematics)
    {
        return factories.GroupBy(pin => pin.SchematicId!.Value)
            .Select(group =>
            {
                var schematic = schematics.GetValueOrDefault(group.Key);
                var active = group.Count(running.Contains);

                return new FactoryLine(group.Key, schematic?.Output.TypeId, group.Count(), colony.CyclesKnown ? active : null,
                    schematic is null ? null : active * schematic.PerHour(schematic.Output.Quantity));
            })
            .OrderByDescending(line => line.Count)
            .ThenBy(line => line.SchematicId)
            .ToList();
    }
}

/// <summary>
/// The factories of one recipe in a colony. <see cref="Running"/> is null while the state is unknown;
/// <see cref="OutputPerHour"/> counts only running factories and is null for a recipe the app does not know.
/// </summary>
public sealed record FactoryLine(int SchematicId, int? OutputTypeId, int Count, int? Running, decimal? OutputPerHour)
{
    public int Idle => Running is { } running ? Count - running : 0;
}
