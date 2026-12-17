using EveIncomeCockpit.App.Trading;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// One item in the sales table. Unknown cost or profit says so instead of 0.
/// </summary>
public sealed class TradeItemRowViewModel(TradeItemRow row)
{
    public string Item { get; } = row.ItemName;

    public string Kind { get; } = UiText.SaleKindName(row.Kind, row.GoodsKind);

    public string Quantity { get; } = UiText.Quantity(row.Quantity);

    public long QuantitySort { get; } = row.Quantity;

    public string Cost { get; } = UiText.PurchaseCost(row.Cost, row.NothingAcquired, row.ProfitIsPartial);

    public decimal CostSort { get; } = row.Cost ?? decimal.MinValue;

    public string Revenue { get; } = UiText.TableIsk(row.Revenue);

    public decimal RevenueSort { get; } = row.Revenue;

    public string Fees { get; } = UiText.TableIsk(row.Fees);

    public decimal FeesSort { get; } = row.Fees;

    public string Profit { get; } = row.Profit is { } profit ? UiText.TableIsk(profit) + (row.ProfitIsPartial ? UiText.PartialMark : "") : UiText.NotFetched;

    public decimal ProfitSort { get; } = row.Profit ?? decimal.MinValue;

    public string MarkupPercent { get; } = MarkupOf(row);

    public decimal MarkupPercentSort { get; } = row.MarkupPercent ?? decimal.MinValue;

    // An unknown profit is not fetched; a known one without any price paid has no markup at all.
    private static string MarkupOf(TradeItemRow row)
    {
        if (row.MarkupPercent is { } percent)
        {
            return UiText.TablePercent(percent / 100m);
        }

        return row.Profit is null ? UiText.NotFetched : UiText.NoMarkup;
    }
}
