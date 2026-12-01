namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Reads how long a response may be reused: Cache-Control before Expires, no-store/no-cache means not at all.
/// </summary>
public static class EsiCachePolicy
{
    public static DateTimeOffset ExpiresAt(HttpResponseMessage response, DateTimeOffset now)
    {
        var cacheControl = response.Headers.CacheControl;

        if (cacheControl is { NoStore: true } or { NoCache: true })
        {
            return now;
        }

        if (cacheControl?.MaxAge is { } maxAge)
        {
            var age = response.Headers.Age ?? TimeSpan.Zero;
            var remaining = maxAge - age;

            return now + (remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
        }

        return response.Content.Headers.Expires ?? now;
    }

    public static bool MayStore(HttpResponseMessage response)
    {
        return response.Headers.CacheControl is not { NoStore: true };
    }
}
