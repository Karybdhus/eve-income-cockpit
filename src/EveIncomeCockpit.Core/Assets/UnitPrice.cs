namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The price used for one unit of a type, with its source.
/// </summary>
public sealed record UnitPrice(int TypeId, decimal Price, PriceSource Source);
