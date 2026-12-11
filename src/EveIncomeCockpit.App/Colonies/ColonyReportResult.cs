using EveIncomeCockpit.Core.Colonies;

namespace EveIncomeCockpit.App.Colonies;

/// <summary>
/// The planetary industry page of one period. <see cref="ProvenIncome"/> is the PI income of the period's sales
/// minus POCO tax, colony construction and bought planetary goods, null when nothing proves any; what the colonies hold is wealth, never income.
/// </summary>
public sealed record ColonyReportResult(
    ColonyOverview Overview,
    IReadOnlyList<ColonyRow> Colonies,
    IReadOnlyList<ProductRow> Sold,
    IReadOnlyList<ProductRow> Stored,
    IReadOnlyList<ProductRow> DailyProduction,
    decimal? ProvenIncome,
    decimal PocoTaxes,
    decimal Construction)
{
    /// <summary>False until any colony list was read: then the page explains how to enable the module.</summary>
    public bool HasColonies { get; init; }

    /// <summary>Planetary goods bought in the period (negative), already deducted from <see cref="ProvenIncome"/>.</summary>
    public decimal Purchases { get; init; }

    /// <summary>The output measured in the assets, as daily averages over the period.</summary>
    public MeasuredOutput Measured { get; init; } = MeasuredOutput.None;

    /// <summary>Bought planetary goods without a known cost; they are missing from <see cref="Purchases"/>.</summary>
    public int UnpricedPurchases { get; init; }

    public decimal Costs => PocoTaxes + Construction + Purchases;

    /// <summary>Estimated value of the stored goods at today's price; null when no stored unit has a price.</summary>
    public decimal? StoredValue => Stored.Any(row => row.Value is not null) ? Stored.Sum(row => row.Value ?? 0m) : null;
}

/// <summary>One colony as the page lists it.</summary>
public sealed record ColonyRow(string Planet, string Character, string PlanetType, int UpgradeLevel, ColonyStatus Status, DateTimeOffset LastUpdate)
{
    public ColonyFactories Factories { get; init; } = ColonyFactories.None;
}

/// <summary>One product line: a PI item with its units (when known) and its amount.</summary>
public sealed record ProductRow(string Name, long? Units, decimal? Value);
