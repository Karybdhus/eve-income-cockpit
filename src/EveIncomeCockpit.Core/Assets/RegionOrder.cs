namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// One public market order of a region, reduced to what pricing needs.
/// </summary>
public sealed record RegionOrder(long OrderId, int TypeId, long LocationId, bool IsBuyOrder, decimal Price);
