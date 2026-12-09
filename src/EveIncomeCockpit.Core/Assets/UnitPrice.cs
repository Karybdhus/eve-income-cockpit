namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The price used for one unit of a type, with its source. <see cref="IsDoubtful"/> marks a price that is used
/// as it is but should be checked by the user (user, 2026-12-09): it never changes the value.
/// </summary>
public sealed record UnitPrice(int TypeId, decimal Price, PriceSource Source, bool IsDoubtful = false);
