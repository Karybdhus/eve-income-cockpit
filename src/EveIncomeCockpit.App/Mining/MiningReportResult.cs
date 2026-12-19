using EveIncomeCockpit.Core.Mining;

namespace EveIncomeCockpit.App.Mining;

/// <summary>
/// The mining page of one period. <see cref="ProvenIncome"/> is the mining income of the period's sales, null when
/// nothing proves any; the estimated value of what was mined is wealth, never income.
/// </summary>
public sealed record MiningReportResult(
    MiningSummary Summary,
    IReadOnlyList<MinedRow> ByType,
    IReadOnlyList<MinedRow> ByCharacter,
    IReadOnlyList<MinedRow> BySystem,
    decimal? ProvenIncome)
{
    /// <summary>False until any mining ledger was read: then the page explains how to enable the module.</summary>
    public bool HasLedger { get; init; }

    /// <summary>The same ore valued at its raw price, shown beside the compressed estimate.</summary>
    public decimal RawEstimatedValue { get; init; }

    /// <summary>The mined value per day or week over the whole period; null before any ledger entry.</summary>
    public MiningCourseResult? Course { get; init; }
}

/// <summary>One line of a mining list: an ore type, character or system with its units and estimated value.</summary>
public sealed record MinedRow(string Name, long Units, decimal? Value);
