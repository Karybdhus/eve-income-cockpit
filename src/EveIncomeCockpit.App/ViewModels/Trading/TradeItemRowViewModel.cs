using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// One item in the sales table. Unknown cost or profit says so instead of 0.
/// </summary>
public sealed class TradeItemRowViewModel(TradeItemRow row)
{
    public string Item { get; } = row.ItemName;

    public string Kind { get; } = UiText.SaleKindName(row.Kind);

    public string Quantity { get; } = UiText.Quantity(row.Quantity);

    public long QuantitySort { get; } = row.Quantity;

    public string AveragePrice { get; } = UiText.Isk(row.AveragePrice);

    public decimal AveragePriceSort { get; } = row.AveragePrice;

    public string AverageCost { get; } = row.AverageCost is { } cost ? UiText.Isk(cost)
        : row.Kind is SaleKind.OpeningStock or SaleKind.Drop or SaleKind.OwnProduction ? UiText.NotBought : UiText.Unknown;

    public decimal AverageCostSort { get; } = row.AverageCost ?? decimal.MinValue;

    public string Revenue { get; } = UiText.Isk(row.Revenue);

    public decimal RevenueSort { get; } = row.Revenue;

    public string Fees { get; } = UiText.Isk(row.Fees);

    public decimal FeesSort { get; } = row.Fees;

    public string Profit { get; } = row.Profit is { } profit ? UiText.Isk(profit) + (row.ProfitIsPartial ? UiText.PartialMark : "") : UiText.Unknown;

    public decimal ProfitSort { get; } = row.Profit ?? decimal.MinValue;

    public string MarginPercent { get; } = row.MarginPercent is { } percent ? UiText.Percent(percent / 100m) : UiText.Unknown;

    public decimal MarginPercentSort { get; } = row.MarginPercent ?? decimal.MinValue;
}
