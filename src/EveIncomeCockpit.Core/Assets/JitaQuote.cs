namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Best buy and best sell price of one type in Jita 4-4 at one moment. A side without orders is null.
/// </summary>
public sealed record JitaQuote(int TypeId, decimal? BestBid, decimal? BestAsk, DateTimeOffset ObservedAt)
{
    /// <summary>
    /// The middle of best bid and best ask, exact to the half cent; rounding happens only after the quantity
    /// is applied. A missing side, a non-positive price or a crossed book (bid above ask) has no midpoint.
    /// </summary>
    public decimal? Midpoint
    {
        get
        {
            if (BestBid is not { } bid || BestAsk is not { } ask || bid <= 0m || ask <= 0m || bid > ask)
            {
                return null;
            }

            return (bid + ask) / 2m;
        }
    }

    /// <summary>The only side of the book when the other has no orders; null when both or neither exist.</summary>
    public decimal? OneSide => (BestBid, BestAsk) switch
    {
        ({ } bid, null) when bid > 0m => bid,
        (null, { } ask) when ask > 0m => ask,
        _ => null,
    };

    /// <summary>Best bid and ask of one type from the orders of a region, restricted to one station.</summary>
    public static JitaQuote FromOrders(int typeId, IEnumerable<RegionOrder> orders, long stationId, DateTimeOffset observedAt)
    {
        ArgumentNullException.ThrowIfNull(orders);

        var atStation = orders.Where(order => order.TypeId == typeId && order.LocationId == stationId).ToList();
        var bids = atStation.Where(order => order.IsBuyOrder).Select(order => (decimal?)order.Price);
        var asks = atStation.Where(order => !order.IsBuyOrder).Select(order => (decimal?)order.Price);

        return new JitaQuote(typeId, bids.Max(), asks.Min(), observedAt);
    }
}
