using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Core.Trading;

namespace EveIncomeCockpit.App.Loyalty;

/// <summary>
/// The LP store page of one period. Received points are null until a balance was read: then they are unknown, not 0.
/// <see cref="IskPerLp"/> is null while no sold store item has a known profit.
/// </summary>
public sealed record LoyaltyStoreReportResult(
    IReadOnlyList<StorePurchaseRow> Purchases,
    IReadOnlyList<StoreSaleRow> Sales,
    IReadOnlyList<LoyaltyCorporationRow> Corporations,
    IReadOnlyList<(DateTime Start, decimal Profit)> ProfitBySlot,
    BucketSize SlotSize,
    decimal Profit,
    long? LpReceived,
    long UnassignedLp)
{
    public long LpSpent => Purchases.Sum(row => row.Lp ?? 0);

    public decimal? IskPerLp
    {
        get
        {
            var priced = Sales.Where(row => row.Profit is not null && row.Lp > 0).ToList();
            var points = priced.Sum(row => row.Lp);

            return points == 0 ? null : priced.Sum(row => row.Profit!.Value) / points;
        }
    }
}

/// <summary>
/// One store purchase, or an <c>lp_store</c> payment no offer explains (<see cref="Matched"/> false: offer, points and
/// recipe stay empty, never guessed).
/// </summary>
public sealed record StorePurchaseRow(
    DateTimeOffset At, string Character, string Corporation, string Item, long? Quantity, long? Lp, decimal Isk, string Recipe, decimal? RecipeCost, bool Matched)
{
    public static StorePurchaseRow Unmatched(StorePayment payment, string character)
    {
        ArgumentNullException.ThrowIfNull(payment);

        return new StorePurchaseRow(payment.At, character, "", "", null, null, -payment.Amount, "", null, Matched: false);
    }
}

/// <summary>
/// One market sale that used store items: the store units' share of the profit and the points those units cost.
/// </summary>
public sealed record StoreSaleRow(TradeResult Sale, string Character, string Item, long StoreUnits, long Lp)
{
    public decimal? Profit => Sale.StoreProfit;

    /// <summary>The store units' share of the sale price.</summary>
    public decimal SalePrice => Share(Sale.Revenue);

    /// <summary>The store units' share of sales tax and listing fee; negative, null while the tax is not known.</summary>
    public decimal? Fees => Sale.Tax is { } tax ? Share(tax + Sale.ListingFee) : null;

    /// <summary>Store ISK and recipe cost of the units sold; null while a recipe cost is not known.</summary>
    public decimal? Cost => Sale.Cover?.CostFrom(Core.Provenance.LotOrigin.LoyaltyStore);

    public decimal? IskPerLp => Lp == 0 ? null : Profit / Lp;

    private decimal Share(decimal amount)
    {
        return Sale.Sale.Quantity == 0 ? 0m : amount * StoreUnits / Sale.Sale.Quantity;
    }
}

/// <summary>Points of one store corporation in the period, all characters together, and its balance now.</summary>
public sealed record LoyaltyCorporationRow(string Corporation, long Received, long Spent, long Unassigned, long Balance);
