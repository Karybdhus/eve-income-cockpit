namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// Income of a period per category. A missing category is unknown (no data or its module is not built yet),
/// which is different from a measured 0. <see cref="Unassigned"/> is incoming money without enough evidence.
/// </summary>
public sealed record IncomeSummary(IReadOnlyDictionary<IncomeCategory, decimal> Known, decimal Unassigned)
{
    /// <summary>
    /// Costs of the whole account that no income category owns, negative: courier rewards, because hauling moves
    /// trade goods as well as ships and fittings. They reduce the total, not a category.
    /// </summary>
    public decimal SharedCosts { get; init; }

    public decimal KnownTotal => Known.Values.Sum() + SharedCosts;

    public bool IsKnown(IncomeCategory category)
    {
        return Known.ContainsKey(category);
    }

    public IEnumerable<IncomeCategory> Unknown => Enum.GetValues<IncomeCategory>().Where(category => !IsKnown(category));
}
