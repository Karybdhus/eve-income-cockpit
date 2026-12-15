using System.Globalization;
using System.Net;
using System.Net.Http.Headers;

namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Reads ESI following CCP's best practices: a valid cache sends no request, ETag/304 revalidates,
/// rate limits pause locally before CCP has to, and contract calls are paced per character.
/// Only GET requests exist; the app never changes anything in the game.
/// </summary>
public sealed class EsiClient
{
    private readonly HttpClient _http;
    private readonly EsiOptions _options;
    private readonly EsiClientServices _services;

    public EsiClient(HttpClient http, EsiOptions options, EsiClientServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        EnsureCompatibilityDateIsNotInFuture(options, services.Clock);

        _http = http;
        _options = options;
        _services = services;
    }

    public async Task<EsiResponse> GetAsync(EsiRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var stored = _services.Cache.Find(request.CacheKey);

        if (stored is not null && stored.ExpiresAt > _services.Clock.GetUtcNow())
        {
            return FromCache(stored, EsiOutcome.CacheValid);
        }

        await WaitForTurnAsync(request, cancellationToken).ConfigureAwait(false);

        using var message = await BuildRequestAsync(request, stored, cancellationToken).ConfigureAwait(false);
        using var response = await SendAsync(message, cancellationToken).ConfigureAwait(false);

        return await HandleResponseAsync(request, stored, response, cancellationToken).ConfigureAwait(false);
    }

    private static void EnsureCompatibilityDateIsNotInFuture(EsiOptions options, TimeProvider clock)
    {
        if (options.CompatibilityDate > DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime))
        {
            throw new ArgumentException("The ESI compatibility date must not be in the future.", nameof(options));
        }
    }

    private async Task WaitForTurnAsync(EsiRequest request, CancellationToken cancellationToken)
    {
        _services.RateGuard.EnsureAllowed(request.RateKey);

        if (request.CharacterId is { } characterId && EsiPacer.Applies(request.Path))
        {
            await _services.Pacer.PaceAsync(characterId, cancellationToken).ConfigureAwait(false);
            _services.RateGuard.EnsureAllowed(request.RateKey);
        }
    }

    private async Task<HttpRequestMessage> BuildRequestAsync(
        EsiRequest request,
        EsiCacheEntry? stored,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, new Uri(_options.BaseUri, request.RelativeUri));
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        message.Headers.Add("X-Compatibility-Date", _options.CompatibilityDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        if (stored?.ETag is { } etag)
        {
            message.Headers.TryAddWithoutValidation("If-None-Match", etag);
        }

        if (request.CharacterId is { } characterId)
        {
            var token = await _services.AccessToken(characterId, cancellationToken).ConfigureAwait(false);
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return message;
    }

    private static readonly TimeSpan TransientRetryDelay = TimeSpan.FromMinutes(1);

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.RequestTimeout);

        try
        {
            return await _http.SendAsync(message, timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new EsiException(EsiErrorKind.Timeout, "ESI did not answer in time.", TransientRetryAt());
        }
        catch (HttpRequestException)
        {
            throw new EsiException(EsiErrorKind.NetworkError, "ESI could not be reached.", TransientRetryAt());
        }
    }

    // A timeout or a dropped connection is usually gone a minute later, so the step waits and the next run resumes it.
    private DateTimeOffset TransientRetryAt()
    {
        return _services.Clock.GetUtcNow() + TransientRetryDelay;
    }

    private async Task<EsiResponse> HandleResponseAsync(
        EsiRequest request,
        EsiCacheEntry? stored,
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var now = _services.Clock.GetUtcNow();
        var expiresAt = EsiCachePolicy.ExpiresAt(response, now);
        _services.RateGuard.ObserveBudget(response, request.RateKey);

        if (response.StatusCode == HttpStatusCode.NotModified && stored is not null)
        {
            return KeepUnchanged(request, stored, response, expiresAt);
        }

        EnsureSuccess(request, response, expiresAt);

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var entry = new EsiCacheEntry(body, response.Headers.ETag?.ToString(), expiresAt,
            response.Content.Headers.LastModified, EsiHeaders.Pages(response), now);

        Store(request, entry, response);

        return FromCache(entry, EsiOutcome.Updated);
    }

    private EsiResponse KeepUnchanged(EsiRequest request, EsiCacheEntry stored, HttpResponseMessage response, DateTimeOffset expiresAt)
    {
        // A 304 proves the stored body belongs to the current version. Keeping the old Last-Modified would mark
        // this page as older than its freshly fetched siblings and block a snapshot route forever.
        var entry = stored with { ExpiresAt = expiresAt, LastModified = response.Content.Headers.LastModified };

        if (EsiCachePolicy.MayStore(response))
        {
            _services.Cache.SaveUnchanged(request.CacheKey, entry);
        }
        else
        {
            _services.Cache.Remove(request.CacheKey);
        }

        return FromCache(entry, EsiOutcome.Unchanged);
    }

    private void EnsureSuccess(EsiRequest request, HttpResponseMessage response, DateTimeOffset expiresAt)
    {
        var status = (int)response.StatusCode;

        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var error = status switch
        {
            420 or 429 => new EsiException(EsiErrorKind.RateLimited, "ESI rate limit reached; retry later.",
                _services.RateGuard.BlockAfterThrottle(response, request.RateKey), status),
            >= 500 => new EsiException(EsiErrorKind.Unavailable, "ESI is temporarily unavailable.",
                _services.RateGuard.BlockAfterServerError(response, request.RateKey, expiresAt), status),
            401 => new EsiException(EsiErrorKind.AuthorizationMissing, "ESI authorization expired; reconnect the character.", null, status),
            403 => new EsiException(EsiErrorKind.AuthorizationMissing, "ESI scope missing or access revoked.", null, status),
            _ => new EsiException(EsiErrorKind.RequestFailed, $"ESI request failed ({status}).", null, status),
        };

        throw error;
    }

    private void Store(EsiRequest request, EsiCacheEntry entry, HttpResponseMessage response)
    {
        if (EsiCachePolicy.MayStore(response))
        {
            _services.Cache.Save(request.CacheKey, entry);
        }
        else
        {
            _services.Cache.Remove(request.CacheKey);
        }
    }

    private static EsiResponse FromCache(EsiCacheEntry entry, EsiOutcome outcome)
    {
        return new EsiResponse(entry.Body, outcome, entry.FetchedAt, entry.ExpiresAt, entry.LastModified, entry.Pages);
    }
}
