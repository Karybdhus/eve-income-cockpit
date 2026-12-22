using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Income;

/// <summary>
/// The income of one period: the summary per category, every journal entry with its classification,
/// and the figures the summary tiles show.
/// </summary>
public sealed record IncomeReportResult(ReportingPeriod Period, IncomeSummary Summary, IReadOnlyList<ClassifiedEntry> Entries)
{
    /// <summary>The money that moved, by group; unlike <see cref="Summary"/> it is no profit.</summary>
    public CashFlowSummary CashFlow { get; } = CashFlowSummary.Of(Entries.Select(item => (item.FlowGroup, item.Entry.Amount ?? 0m)));

    /// <summary>The stored journal covers the whole period, so a group without a payment was 0.</summary>
    public bool IsCovered { get; init; }

    public decimal FeesAndTaxes { get; init; }

    /// <summary>POCO tax of the period (negative); already part of the planetary industry income.</summary>
    public decimal PocoTaxes { get; init; }

    /// <summary>Colony construction paid in the period (negative); already part of the planetary industry income.</summary>
    public decimal PlanetaryConstruction { get; init; }

    /// <summary>Planetary goods bought in the period (negative); already part of the planetary industry income.</summary>
    public decimal PlanetaryPurchases { get; init; }

    /// <summary>Bought planetary goods of the period whose cost is unknown; they are missing from <see cref="PlanetaryPurchases"/>.</summary>
    public int PlanetaryPurchasesUnpriced { get; init; }

    /// <summary>Planetary goods picked up from the colonies and brought back to them in the period, measured in the assets.</summary>
    public PlanetaryOutputResult PlanetaryOutput { get; init; } = PlanetaryOutputResult.None;

    /// <summary>Market sales of the period whose profit is unknown; their profit is missing from every category.</summary>
    public int SalesWithUnknownProfit { get; init; }

    /// <summary>The revenue of <see cref="SalesWithUnknownProfit"/>, so the hint can say how much is open.</summary>
    public decimal UnknownProfitRevenue { get; init; }

    /// <summary>Market sales of own production by item type, after tax and fees.</summary>
    public IReadOnlyDictionary<int, decimal> MarketProductionByType { get; init; } = new Dictionary<int, decimal>();

    /// <summary>
    /// What each item type brought in the period's paid sale and buyback contracts, by the income split's weights.
    /// Payments the user assigned by hand are left out.
    /// </summary>
    public IReadOnlyList<ContractLineAmount> ContractSales { get; init; } = [];

    public IReadOnlyList<UnassignedGroup> UnassignedByType { get; init; } = [];

    /// <summary>Sum of the latest stored balance of every character; null if none is known yet.</summary>
    public decimal? WalletBalance { get; init; }

    public int CharacterCount { get; init; }

    public DateTimeOffset? LastCompleteSync { get; init; }
}
