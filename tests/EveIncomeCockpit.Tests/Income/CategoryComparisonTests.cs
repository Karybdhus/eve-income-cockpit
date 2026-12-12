using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Tests.Income;

public sealed class CategoryComparisonTests
{
    [Fact]
    public void Categories_known_in_either_period_are_compared_and_a_missing_side_stays_unknown()
    {
        var current = new IncomeSummary(new Dictionary<IncomeCategory, decimal> { [IncomeCategory.Ratting] = 1_000m, [IncomeCategory.Mining] = 200m }, 0m);
        var previous = new IncomeSummary(new Dictionary<IncomeCategory, decimal> { [IncomeCategory.Ratting] = 1_500m, [IncomeCategory.Loot] = 50m }, 0m);

        var rows = CategoryComparison.Of(current, previous);

        Assert.Equal([IncomeCategory.Ratting, IncomeCategory.Mining, IncomeCategory.Loot], rows.Select(row => row.Category));
        Assert.Equal(-500m, rows[0].Change);
        Assert.Null(rows[1].Previous);
        Assert.Null(rows[1].Change);
        Assert.Null(rows[2].Current);
    }

    [Fact]
    public void Without_a_previous_period_every_change_is_unknown()
    {
        var current = new IncomeSummary(new Dictionary<IncomeCategory, decimal> { [IncomeCategory.Ratting] = 1_000m }, 0m);

        var row = Assert.Single(CategoryComparison.Of(current, null));

        Assert.Null(row.Previous);
        Assert.Null(row.Change);
    }

    [Fact]
    public void Opening_stock_sales_are_no_income_area()
    {
        var current = new IncomeSummary(new Dictionary<IncomeCategory, decimal> { [IncomeCategory.Ratting] = 1_000m, [IncomeCategory.OpeningStockSale] = 9_000m }, 0m);

        var row = Assert.Single(CategoryComparison.Of(current, null));

        Assert.Equal(IncomeCategory.Ratting, row.Category);
        Assert.Equal(1_000m, current.KnownTotal);
    }
}
