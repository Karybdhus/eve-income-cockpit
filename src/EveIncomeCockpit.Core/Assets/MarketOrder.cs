namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// One personal market order, open unless <see cref="State"/> says otherwise. <see cref="Escrow"/> is the ISK held for a buy order; ESI omits it for
/// sell orders, and a buy order without it makes the escrow total unknown.
/// </summary>
public sealed record MarketOrder(
    long OrderId,
    int TypeId,
    long LocationId,
    bool IsBuyOrder,
    decimal Price,
    long VolumeRemain,
    long VolumeTotal,
    decimal? Escrow,
    DateTimeOffset Issued)
{
    public MarketOrderState State { get; init; }

    /// <summary>How far a buy order reaches, as ESI names it; null if it was not read.</summary>
    public string? Range { get; init; }
}
