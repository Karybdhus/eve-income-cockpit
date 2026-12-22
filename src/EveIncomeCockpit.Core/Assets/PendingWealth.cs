namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// What is offered for sale right now, at the user's own prices and before tax: open sell orders and open sale
/// contracts. It is not secured wealth, but it is still the user's, so it is always shown beside the secured part.
/// </summary>
public sealed record PendingWealth(decimal? SellOrders, decimal? Contracts)
{
    /// <summary>Unknown without the sell orders; contracts that were never read are left out and named as missing instead.</summary>
    public decimal? Total => SellOrders is { } orders ? orders + (Contracts ?? 0m) : null;

    /// <summary>What the offered goods are worth at market prices; null while unknown or for a past moment.</summary>
    public decimal? MarketValue { get; init; }

    /// <summary>
    /// The secured wealth if every listing were cancelled now. It takes the goods at market value, not at the asking
    /// price, so listing an item never changes it. Unknown as soon as one part is.
    /// </summary>
    public decimal? OverallWith(decimal? secured)
    {
        return Total is null ? null : secured + MarketValue;
    }
}
