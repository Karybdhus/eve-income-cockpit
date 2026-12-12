namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// One income category in a period beside the period before it. A category without any figure is unknown in that
/// period, never 0, so its change is unknown too.
/// </summary>
public sealed record CategoryComparison(IncomeCategory Category, decimal? Current, decimal? Previous)
{
    public decimal? Change => Current is { } current && Previous is { } previous ? current - previous : null;

    /// <summary>Every earned category known in either period, largest current amount first; liquidation is no income area.</summary>
    public static IReadOnlyList<CategoryComparison> Of(IncomeSummary current, IncomeSummary? previous)
    {
        ArgumentNullException.ThrowIfNull(current);

        return Enum.GetValues<IncomeCategory>()
            .Where(IncomeSummary.IsEarned)
            .Select(category => new CategoryComparison(category, AmountOf(current, category), previous is null ? null : AmountOf(previous, category)))
            .Where(row => row.Current is not null || row.Previous is not null)
            .OrderByDescending(row => row.Current ?? decimal.MinValue)
            .ThenByDescending(row => row.Previous)
            .ToList();
    }

    private static decimal? AmountOf(IncomeSummary summary, IncomeCategory category)
    {
        return summary.Known.TryGetValue(category, out var amount) ? amount : null;
    }
}
