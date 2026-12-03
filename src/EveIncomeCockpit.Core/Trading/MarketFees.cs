namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// Expected broker fees of placing and of changing an order, both at least 100 ISK. A price change pays the
/// discounted fee on the new order value plus the full fee on any increase of the value.
/// </summary>
public static class MarketFees
{
    public const decimal MinimumFee = 100m;

    public static decimal Listing(decimal rate, decimal orderValue)
    {
        return Math.Max(MinimumFee, rate * orderValue);
    }

    public static decimal Relist(decimal rate, decimal relistDiscount, decimal newValue, decimal oldValue)
    {
        return Math.Max(MinimumFee, (1m - relistDiscount) * rate * newValue + rate * Math.Max(newValue - oldValue, 0m));
    }
}
