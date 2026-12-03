namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// One open personal market order. <see cref="Escrow"/> is the ISK held for a buy order; ESI omits it for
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
    DateTimeOffset Issued);
