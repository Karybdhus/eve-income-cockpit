using EveIncomeCockpit.App.Trading;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// One sale in the list by time. Unknown profit says so instead of 0.
/// </summary>
public sealed class TradeSaleRowViewModel(TradeSaleRow row)
{
    public string At { get; } = UiText.DateTime(row.At);

    public DateTimeOffset AtSort { get; } = row.At;

    public string Character { get; } = row.CharacterName;

    public string Item { get; } = row.ItemName;

    public string Kind { get; } = UiText.SaleKindName(row.Kind, row.GoodsKind);

    public string Quantity { get; } = UiText.Quantity(row.Quantity);

    public long QuantitySort { get; } = row.Quantity;

    public string Cost { get; } = UiText.PurchaseCost(row.Cost, row.NothingAcquired);

    public decimal CostSort { get; } = row.Cost ?? decimal.MinValue;

    public string Revenue { get; } = UiText.TableIsk(row.Revenue);

    public decimal RevenueSort { get; } = row.Revenue;

    public string Fees { get; } = UiText.TableIsk(row.Fees);

    public decimal FeesSort { get; } = row.Fees;

    public string Profit { get; } = row.Profit is { } profit ? UiText.TableIsk(profit) : UiText.NotFetched;

    public decimal ProfitSort { get; } = row.Profit ?? decimal.MinValue;
}
