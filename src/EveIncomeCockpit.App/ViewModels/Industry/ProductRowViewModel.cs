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

    public string Cost { get; } = UiText.TableIskOrNotFetched(row.Result.Cost);

    // Unknown amounts sort below every known one.
    public decimal CostSort { get; } = row.Result.Cost ?? decimal.MinValue;

    public string Profit { get; } = UiText.TableIskOrNotFetched(row.Result.Profit);

    public decimal ProfitSort { get; } = row.Result.Profit ?? decimal.MinValue;
}
