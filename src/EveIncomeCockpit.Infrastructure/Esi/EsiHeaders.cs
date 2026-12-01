using System.Globalization;
using System.Text.RegularExpressions;

namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Parses the ESI-specific response headers. Missing or malformed values return null.
/// </summary>
public static partial class EsiHeaders
{
    public static int? Number(HttpResponseMessage response, string name)
    {
        var value = Value(response, name);

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
    }

    public static int Pages(HttpResponseMessage response)
    {
        return Number(response, "X-Pages") is > 0 and var pages ? pages : 1;
    }

    /// <summary>The bucket size and window of the route group, e.g. "150/15m".</summary>
    public static (int Tokens, TimeSpan Window)? RateLimit(HttpResponseMessage response)
    {
        var match = RateLimitPattern().Match(Value(response, "X-Ratelimit-Limit") ?? string.Empty);

        if (!match.Success)
        {
            return null;
        }

        var tokens = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var amount = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        var window = match.Groups[3].Value == "h" ? TimeSpan.FromHours(amount) : TimeSpan.FromMinutes(amount);

        return (tokens, window);
    }

    /// <summary>Retry-After as an absolute time; seconds or HTTP date.</summary>
    public static DateTimeOffset? RetryAfter(HttpResponseMessage response, DateTimeOffset now)
    {
        var retryAfter = response.Headers.RetryAfter;

        if (retryAfter?.Delta is { } delta)
        {
            return now + delta;
        }

        return retryAfter?.Date;
    }

    private static string? Value(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault()?.Trim() : null;
    }

    [GeneratedRegex(@"^(\d+)/(\d+)([mh])$", RegexOptions.CultureInvariant)]
    private static partial Regex RateLimitPattern();
}
