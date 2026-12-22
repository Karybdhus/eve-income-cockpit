using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// How many units an order had left, as ESI reported it: first at <see cref="FirstSeen"/>, last at <see cref="LastSeen"/>.
/// Units of an order only ever go down, so every reading limits what the order can have traded before it.
/// </summary>
/// <param name="CharacterId">The owner of the order.</param>
/// <param name="OrderId">The order.</param>
/// <param name="State">Open, or how it ended.</param>
/// <param name="UnitsLeft">Units not traded; of a closed order they never will be.</param>
/// <param name="Range">ESI's range ("station", "solarsystem", "region" or a number of jumps); null if it was never read.</param>
/// <param name="FirstSeen">The earliest reading with these units.</param>
/// <param name="LastSeen">The latest reading with these units.</param>
public sealed record OrderReading(
    long CharacterId,
    long OrderId,
    MarketOrderState State,
    long UnitsLeft,
    string? Range,
    DateTimeOffset FirstSeen,
    DateTimeOffset LastSeen);
