using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;

namespace EveIncomeCockpit.App.Colonies;

/// <summary>
/// Turns the output measured in the assets into daily averages over the part of the period the measurements cover:
/// the products that came out of the colonies on balance, and what went back into them (own goods fed to factories
/// and bought inputs). Valued at today's price like the recipe estimate.
/// </summary>
public static class ColonyOutputReport
{
    public static MeasuredOutput Daily(PlanetaryOutputResult output, IReadOnlyDictionary<int, ItemType> types, PriceBook prices)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(prices);

        // Less than a day of measurements says nothing about a daily average.
        if (output.Observed is not { } observed || observed < TimeSpan.FromDays(1))
        {
            return MeasuredOutput.None;
        }

        var days = (decimal)observed.TotalDays;
        decimal? ValueOf(int typeId, decimal units) => prices.Find(typeId)?.Price * units;

        var products = output.Movements.Where(movement => movement.Net > 0)
            .Select(movement => (movement.TypeId, Units: movement.Net / days))
            .Select(product => new ProductRow(ColonyReport.NameOf(types, product.TypeId), (long)Math.Round(product.Units), ValueOf(product.TypeId, product.Units)))
            .OrderByDescending(row => row.Value ?? -1m)
            .ThenByDescending(row => row.Units)
            .ToList();
        var inputs = output.Movements.Where(movement => movement.Net < 0).Select(movement => ValueOf(movement.TypeId, -movement.Net / days)).ToList();

        return new MeasuredOutput(products, Sum(products.Select(row => row.Value)), Sum(inputs), observed);
    }

    // Unknown as soon as one part has no price: a partial sum would look like the whole.
    private static decimal? Sum(IEnumerable<decimal?> values)
    {
        var list = values.ToList();

        return list.TrueForAll(value => value is not null) ? list.Sum(value => value!.Value) : null;
    }
}

/// <summary>
/// The measured daily output: products per day, their value, the value per day brought back into the colonies, and
/// the time the measurements cover. <see cref="Observed"/> is null when the period holds less than a day of them.
/// </summary>
public sealed record MeasuredOutput(IReadOnlyList<ProductRow> Products, decimal? ProductValue, decimal? InputValue, TimeSpan? Observed)
{
    public static MeasuredOutput None { get; } = new([], null, null, null);

    public decimal? NetValue => ProductValue - InputValue;
}
