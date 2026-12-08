namespace EveIncomeCockpit.Core.Colonies;

/// <summary>
/// A planetary factory recipe from CCP's static data: one cycle turns the inputs into the output.
/// </summary>
public sealed record PlanetSchematic(int SchematicId, TimeSpan CycleTime, IReadOnlyList<SchematicItem> Inputs, SchematicItem Output)
{
    public decimal PerHour(long quantity)
    {
        return quantity * 3600m / (decimal)CycleTime.TotalSeconds;
    }
}

/// <summary>Units of one item type a schematic consumes or makes per cycle.</summary>
public sealed record SchematicItem(int TypeId, long Quantity);

/// <summary>What an extractor reported per cycle. The real yield falls over the program, so the rate is an approximation.</summary>
public sealed record ExtractorRate(TimeSpan CycleTime, long QuantityPerCycle)
{
    public decimal PerHour => CycleTime > TimeSpan.Zero ? QuantityPerCycle * 3600m / (decimal)CycleTime.TotalSeconds : 0m;
}
