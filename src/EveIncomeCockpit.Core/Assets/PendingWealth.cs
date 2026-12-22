namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// What is offered for sale right now, at the user's own prices and before tax: open sell orders and open sale
/// contracts. It is not secured wealth, but it is still the user's, so it is always shown beside the secured part.
/// </summary>
public sealed record PendingWealth(decimal? SellOrders, decimal? Contracts)
{
    /// <summary>Unknown without the sell orders; contracts that were never read are left out and named as missing instead.</summary>
    public decimal? Total => SellOrders is { } orders ? orders + (Contracts ?? 0m) : null;

    /// <summary>Secured and pending wealth together; unknown as soon as one of them is.</summary>
    public decimal? TotalWith(decimal? secured)
    {
        return secured + Total;
    }
}
