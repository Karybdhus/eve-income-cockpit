namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// How one contract receipt counts as income. The categories are always an assumption from the item types;
/// <see cref="ByQuantity"/> marks a mixed contract whose split had to use quantities instead of values.
/// </summary>
public sealed record ContractIncome(IReadOnlyList<IncomeShare> Shares, bool ByQuantity)
{
    public bool IsMixed => Shares.Count > 1;

    /// <summary>The receipt split over the sold lines, before any purchase cost; empty for a contract without items.</summary>
    public IReadOnlyList<ContractLineAmount> Lines { get; init; } = [];
}

/// <summary>The part of a contract receipt one sold line brought, by the same weights as the income split.</summary>
public sealed record ContractLineAmount(int TypeId, long Quantity, decimal Amount);
