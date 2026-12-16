using EveIncomeCockpit.App.Industry;

namespace EveIncomeCockpit.App.ViewModels.Industry;

/// <summary>One product's market result.</summary>
public sealed class ProductRowViewModel(ProductRow row)
{
    public string Name { get; } = row.Name;

    public string Units { get; } = UiText.Quantity(row.Result.Units);

    public long UnitsSort { get; } = row.Result.Units;

    public string Revenue { get; } = UiText.TableIsk(row.Result.Revenue);

    public decimal RevenueSort { get; } = row.Result.Revenue;

    public string Cost { get; } = row.Result.Cost is { } cost ? UiText.TableIsk(cost) : UiText.NotFetched;

    // Unknown amounts sort below every known one.
    public decimal CostSort { get; } = row.Result.Cost ?? decimal.MinValue;

    public string Profit { get; } = row.Result.Profit is { } profit ? UiText.TableIsk(profit) : UiText.NotFetched;

    public decimal ProfitSort { get; } = row.Result.Profit ?? decimal.MinValue;
}
