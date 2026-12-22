using EveIncomeCockpit.Infrastructure.Esi;

namespace EveIncomeCockpit.Infrastructure.Trading;

/// <summary>
/// When ESI built an order list. Trades since then are not in it yet, so the time it was read would claim too much.
/// </summary>
internal static class OrderDataTime
{
    /// <summary>The oldest page decides: its cache was built one lifetime before it expires.</summary>
    public static DateTimeOffset Of(IEnumerable<EsiResponse> pages, TimeSpan cacheLifetime, DateTimeOffset now)
    {
        var built = pages.Min(page => page.ExpiresAt) - cacheLifetime;

        return built < now ? built : now;
    }
}
