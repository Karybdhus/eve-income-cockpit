using EveIncomeCockpit.App.Loyalty;
using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Loyalty;

/// <summary>One store purchase or unassigned store payment in the table.</summary>
public sealed class StorePurchaseRowViewModel(StorePurchaseRow row)
{
    public string At { get; } = UiText.DateTime(row.At);

    public DateTimeOffset AtSort { get; } = row.At;

    public string Character { get; } = row.Character;

    public string Corporation { get; } = row.Corporation;

    public string Item { get; } = row.Matched ? row.Item : UiText.NotAssigned;

    public string Quantity { get; } = row.Quantity is { } quantity ? UiText.Quantity(quantity) : "";

    public long QuantitySort { get; } = row.Quantity ?? 0;

    public string Lp { get; } = row.Lp is { } points ? UiText.Quantity(points) : "";

    public long LpSort { get; } = row.Lp ?? 0;

    // Paid ISK is money going out, so it shows as negative like every other cost.
    public string Isk { get; } = UiText.TableIsk(-row.Isk);

    public decimal IskSort { get; } = -row.Isk;

    public string Recipe { get; } = row.Recipe;

    public string RecipeCost { get; } = !row.Matched || row.Recipe.Length == 0 ? "" : row.RecipeCost is { } cost ? UiText.TableIsk(-cost) : UiText.NotFetched;

    public decimal RecipeCostSort { get; } = -(row.RecipeCost ?? 0m);

    public string Assigned { get; } = row.Matched ? UiText.Yes : UiText.No;
}

/// <summary>One sale of store items in the table; unknown profit says so instead of 0.</summary>
public sealed class StoreSaleRowViewModel(StoreSaleRow row)
{
    public string At { get; } = UiText.DateTime(row.Sale.Sale.Date);

    public DateTimeOffset AtSort { get; } = row.Sale.Sale.Date;

    public string Character { get; } = row.Character;

    public string Item { get; } = row.Item;

    public string Quantity { get; } = UiText.Quantity(row.StoreUnits);

    public long QuantitySort { get; } = row.StoreUnits;

    public string Cost { get; } = row.Cost is { } cost ? UiText.TableIsk(cost) : UiText.NotFetched;

    public decimal CostSort { get; } = row.Cost ?? decimal.MinValue;

    public string Revenue { get; } = UiText.TableIsk(row.SalePrice);

    public decimal RevenueSort { get; } = row.SalePrice;

    public string Fees { get; } = row.Fees is { } fees ? UiText.TableIsk(fees) : UiText.NotFetched;

    public decimal FeesSort { get; } = row.Fees ?? decimal.MinValue;

    public string Profit { get; } = row.Profit is { } profit ? UiText.TableIsk(profit) : UiText.NotFetched;

    public decimal ProfitSort { get; } = row.Profit ?? decimal.MinValue;

    public string Lp { get; } = UiText.Quantity(row.Lp);

    public long LpSort { get; } = row.Lp;

    public string IskPerLp { get; } = UiText.TableIskPerLp(row.IskPerLp);

    public decimal IskPerLpSort { get; } = row.IskPerLp ?? decimal.MinValue;
}

/// <summary>The points of one store corporation in the table.</summary>
public sealed class LoyaltyCorporationRowViewModel(LoyaltyCorporationRow row)
{
    public string Corporation { get; } = row.Corporation;

    public string Received { get; } = UiText.Quantity(row.Received);

    public long ReceivedSort { get; } = row.Received;

    public string Spent { get; } = UiText.Quantity(row.Spent);

    public long SpentSort { get; } = row.Spent;

    public string Unassigned { get; } = UiText.Quantity(row.Unassigned);

    public long UnassignedSort { get; } = row.Unassigned;

    public string Balance { get; } = UiText.Quantity(row.Balance);

    public long BalanceSort { get; } = row.Balance;
}

/// <summary>The store purchases of the period, newest first.</summary>
public sealed class StorePurchasesTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<StorePurchaseRowViewModel>("loyalty.purchases", layout);

/// <summary>The sales of store items of the period, newest first.</summary>
public sealed class StoreSalesTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<StoreSaleRowViewModel>("loyalty.sales", layout);

/// <summary>The store corporations with points, most active first.</summary>
public sealed class LoyaltyCorporationsTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<LoyaltyCorporationRowViewModel>("loyalty.corporations", layout);
