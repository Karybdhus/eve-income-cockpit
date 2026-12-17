namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// The units of one sale that came from one origin, with their share of the revenue and of the sales tax and listing
/// fee. The cost is what those units cost (0 for units nobody paid for), null when a price paid is unknown; the
/// profit also needs the sale's linked tax.
/// </summary>
public sealed record SalePart(SaleKind Kind, long Quantity, decimal Revenue, decimal Fees, decimal? Cost, bool FeesKnown)
{
    public decimal? Profit => Cost is { } cost && FeesKnown ? Revenue + Fees - cost : null;
}
