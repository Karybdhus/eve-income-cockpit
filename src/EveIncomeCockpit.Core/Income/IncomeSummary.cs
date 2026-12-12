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

    /// <summary>
    /// What the account earned: every earned category plus shared costs. Opening stock sales are left out, because
    /// selling what was already there turns wealth into ISK and earns nothing (user decision 2026-12-12).
    /// </summary>
    public decimal KnownTotal => Earned.Sum(pair => pair.Value) + SharedCosts;

    /// <summary>Known categories that count as income, without liquidated opening stock.</summary>
    public IEnumerable<KeyValuePair<IncomeCategory, decimal>> Earned => Known.Where(pair => IsEarned(pair.Key));

    /// <summary>ISK from selling opening stock in the period; null when trading is unknown.</summary>
    public decimal? Liquidation => Known.TryGetValue(IncomeCategory.OpeningStockSale, out var amount) ? amount : null;

    public static bool IsEarned(IncomeCategory category)
    {
        return category != IncomeCategory.OpeningStockSale;
    }

    public bool IsKnown(IncomeCategory category)
    {
        return Known.ContainsKey(category);
    }

    /// <summary>Every category that had nothing in a period the wallet covers earned 0, not an unknown amount.</summary>
    public IncomeSummary WithEveryCategory()
    {
        var known = Enum.GetValues<IncomeCategory>().ToDictionary(category => category, category => Known.GetValueOrDefault(category));

        return this with { Known = known };
    }

    public IEnumerable<IncomeCategory> Unknown => Enum.GetValues<IncomeCategory>().Where(category => !IsKnown(category));
}
