namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Keeps the app well below CCP's limits: the global error budget, the floating token bucket per route group
/// and character, real 420/429 answers with Retry-After and server errors. Blocks are local and persistent.
/// </summary>
public sealed class EsiRateGuard(EsiRateBlockStore blocks, TimeProvider clock)
{
    public const string GlobalKey = "global";

    // CCP allows about 100 errors per minute before every route answers 420; a fifth of it stays unused.
    private const int ErrorBudgetReserve = 20;
    private const int ErrorLimited = 420;

    private static readonly TimeSpan DefaultRetry = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan LongestBucketPause = TimeSpan.FromHours(24);

    /// <summary>Throws a local rate limit error while the group or the whole app is paused.</summary>
    public void EnsureAllowed(string rateKey)
    {
        var until = BlockedUntil(rateKey);

        if (until is { } retryAt && retryAt > clock.GetUtcNow())
        {
            throw new EsiException(EsiErrorKind.RateLimited, "ESI requests are paused locally to respect rate limits.", retryAt);
        }
    }

    /// <summary>Reads the error and bucket budget of every response and pauses before a limit is reached.</summary>
    public void ObserveBudget(HttpResponseMessage response, string rateKey)
    {
        ObserveErrorBudget(response);
        ObserveBucket(response, rateKey);
    }

    /// <summary>
    /// 429: pause the group until Retry-After (60 s if missing or malformed). 420 means the error limit was hit,
    /// which CCP enforces on every route, so the whole app pauses.
    /// </summary>
    public DateTimeOffset BlockAfterThrottle(HttpResponseMessage response, string rateKey)
    {
        ArgumentNullException.ThrowIfNull(response);

        var now = clock.GetUtcNow();
        var retryAt = EsiHeaders.RetryAfter(response, now) ?? now + DefaultRetry;
        var key = (int)response.StatusCode == ErrorLimited ? GlobalKey : rateKey;

        return Block(key, retryAt);
    }

    /// <summary>5xx: at least one minute pause, or longer if the server or the cache says so.</summary>
    public DateTimeOffset BlockAfterServerError(HttpResponseMessage response, string rateKey, DateTimeOffset expiresAt)
    {
        var now = clock.GetUtcNow();
        var retryAt = Later(Later(now + DefaultRetry, EsiHeaders.RetryAfter(response, now) ?? now), expiresAt);

        return Block(rateKey, retryAt);
    }

    private void ObserveErrorBudget(HttpResponseMessage response)
    {
        if (EsiHeaders.Number(response, "X-ESI-Error-Limit-Remain") is <= ErrorBudgetReserve)
        {
            var reset = EsiHeaders.Number(response, "X-ESI-Error-Limit-Reset") ?? 60;
            Block(GlobalKey, clock.GetUtcNow() + TimeSpan.FromSeconds(reset));
        }
    }

    // The floating bucket has no reset header, so a full advertised window is the safe pause.
    // The reserve keeps room for at least two successful requests (2 tokens each).
    private void ObserveBucket(HttpResponseMessage response, string rateKey)
    {
        var remaining = EsiHeaders.Number(response, "X-Ratelimit-Remaining");
        var limit = EsiHeaders.RateLimit(response);

        if (remaining is null || limit is null)
        {
            return;
        }

        var reserve = Math.Max(4, (int)Math.Ceiling(limit.Value.Tokens * 0.05));

        if (remaining <= reserve)
        {
            var pause = limit.Value.Window < LongestBucketPause ? limit.Value.Window : LongestBucketPause;
            blocks.Block(rateKey, clock.GetUtcNow() + pause);
        }
    }

    private DateTimeOffset Block(string rateKey, DateTimeOffset retryAt)
    {
        var until = BlockedUntil(rateKey) is { } existing ? Later(existing, retryAt) : retryAt;
        blocks.Block(rateKey, until);

        return until;
    }

    private DateTimeOffset? BlockedUntil(string rateKey)
    {
        var group = blocks.BlockedUntil(rateKey);
        var global = blocks.BlockedUntil(GlobalKey);

        return group is { } groupUntil && global is { } globalUntil ? Later(groupUntil, globalUntil) : group ?? global;
    }

    private static DateTimeOffset Later(DateTimeOffset first, DateTimeOffset second)
    {
        return first > second ? first : second;
    }
}
