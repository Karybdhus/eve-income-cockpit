namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// How one contract receipt counts as income. The categories are always an assumption from the item types;
/// <see cref="ByQuantity"/> marks a mixed contract whose split had to use quantities instead of values.
/// </summary>
public sealed record ContractIncome(IReadOnlyList<IncomeShare> Shares, bool ByQuantity)
{
    public bool IsMixed => Shares.Count > 1;
}
