using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;

namespace EveIncomeCockpit.App.Colonies;

/// <summary>
/// Turns the factory figures of the colonies into page rows: the recipes of one colony with their product names, and
/// what all colonies make per day while their stock lasts.
/// </summary>
public static class ColonyFactoryReport
{
    public static ColonyFactories Of(ColonyProduction production, Colony colony, IReadOnlyDictionary<int, ItemType> types)
    {
        ArgumentNullException.ThrowIfNull(production);
        ArgumentNullException.ThrowIfNull(colony);

        if (production.Factories == 0)
        {
            return ColonyFactories.None;
        }

        var lines = production.Lines
            .Select(line => new FactoryRow(line.OutputTypeId is { } output ? ColonyReport.NameOf(types, output) : UiText.UnknownSchematic(line.SchematicId), line.Count, line.Running))
            .ToList();

        return new ColonyFactories(lines, production.Factories, colony.CyclesKnown ? production.Running : null, production.SuppliedUntil,
            production.ShortestInputTypeId is { } input ? ColonyReport.NameOf(types, input) : null);
    }

    /// <summary>
    /// Units per day of every product, counting only colonies whose stock still lasts now. An estimate from the
    /// last update, valued at today's price.
    /// </summary>
    public static IReadOnlyList<ProductRow> Daily(IEnumerable<ColonyProduction> productions, DateTimeOffset now, IReadOnlyDictionary<int, ItemType> types, PriceBook prices)
    {
        ArgumentNullException.ThrowIfNull(prices);

        return productions.Where(production => production.SuppliedAt(now))
            .SelectMany(production => production.Lines)
            .Where(line => line.OutputTypeId is not null && line.OutputPerHour is > 0m)
            .GroupBy(line => line.OutputTypeId!.Value)
            .Select(group => (TypeId: group.Key, Units: (long)Math.Round(group.Sum(line => line.OutputPerHour!.Value) * 24m)))
            .Select(product => new ProductRow(ColonyReport.NameOf(types, product.TypeId), product.Units, prices.Find(product.TypeId)?.Price * product.Units))
            .OrderByDescending(row => row.Value ?? -1m)
            .ThenByDescending(row => row.Units)
            .ToList();
    }
}

/// <summary>
/// The factories of one colony. <see cref="Running"/> is null until a read reported cycle starts;
/// <see cref="SuppliedUntil"/> is when the first input runs out by the estimate, null when none does.
/// </summary>
public sealed record ColonyFactories(IReadOnlyList<FactoryRow> Lines, int Count, int? Running, DateTimeOffset? SuppliedUntil, string? ShortestInput)
{
    public static ColonyFactories None { get; } = new([], 0, null, null, null);
}

/// <summary>The factories of one recipe in a colony, named by their product.</summary>
public sealed record FactoryRow(string Product, int Count, int? Running);
