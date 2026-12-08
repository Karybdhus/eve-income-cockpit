using System.Net;
using System.Net.Http.Headers;

using EveIncomeCockpit.Infrastructure.Esi;

namespace EveIncomeCockpit.Tests.Esi;

public sealed class EsiCacheTests : IDisposable
{
    private readonly EsiFixture _esi = new();

    [Fact]
    public async Task A_valid_cache_sends_no_request()
    {
        _esi.Server.Reply(() => Cached("1000.5", maxAgeSeconds: 120, etag: "\"v1\""));

        var first = await _esi.Client.GetAsync(EsiFixture.Wallet, TestContext.Current.CancellationToken);
        _esi.Clock.Advance(TimeSpan.FromSeconds(119));
        var second = await _esi.Client.GetAsync(EsiFixture.Wallet, TestContext.Current.CancellationToken);

        Assert.Single(_esi.Server.Requests);
        Assert.Equal(EsiOutcome.Updated, first.Outcome);
        Assert.Equal(EsiOutcome.CacheValid, second.Outcome);
        Assert.Equal("1000.5", second.Body);
    }

    [Fact]
    public async Task Every_request_names_the_compatibility_date_and_only_authenticated_ones_carry_a_token()
    {
        _esi.Server.Reply(() => Cached("1", maxAgeSeconds: 60));
        _esi.Server.Reply(() => Cached("[]", maxAgeSeconds: 60));

        await _esi.Client.GetAsync(EsiFixture.Wallet, TestContext.Current.CancellationToken);
        await _esi.Client.GetAsync(new EsiRequest("/markets/prices", "market"), TestContext.Current.CancellationToken);

        var (authenticated, anonymous) = (_esi.Server.Requests[0], _esi.Server.Requests[1]);
        Assert.Equal("2026-08-18", authenticated.Headers.GetValues("X-Compatibility-Date").Single());
        Assert.Equal("Bearer token-90000001", authenticated.Headers.Authorization?.ToString());
        Assert.Null(anonymous.Headers.Authorization);
        Assert.Equal(HttpMethod.Get, anonymous.Method);
    }

    [Fact]
    public async Task An_expired_cache_is_revalidated_with_its_etag_and_304_keeps_the_data()
    {
        _esi.Server.Reply(() => Cached("1000.5", maxAgeSeconds: 60, etag: "\"v1\""));
        _esi.Server.Reply(() => Cached(string.Empty, maxAgeSeconds: 60, status: HttpStatusCode.NotModified));

        await _esi.Client.GetAsync(EsiFixture.Wallet, TestContext.Current.CancellationToken);
        _esi.Clock.Advance(TimeSpan.FromSeconds(61));
        var revalidated = await _esi.Client.GetAsync(EsiFixture.Wallet, TestContext.Current.CancellationToken);

        Assert.Equal("\"v1\"", _esi.Server.Requests[1].Headers.IfNoneMatch.Single().ToString());
        Assert.Equal(EsiOutcome.Unchanged, revalidated.Outcome);
        Assert.Equal("1000.5", revalidated.Body);
        Assert.Equal(_esi.Clock.GetUtcNow().AddSeconds(60), revalidated.ExpiresAt);

        // The 304 only moved the expiry on; the stored body still answers until then.
        _esi.Clock.Advance(TimeSpan.FromSeconds(30));
        var reused = await _esi.Client.GetAsync(EsiFixture.Wallet, TestContext.Current.CancellationToken);
        Assert.Equal((EsiOutcome.CacheValid, "1000.5"), (reused.Outcome, reused.Body));
    }

    [Fact]
    public async Task No_store_responses_are_never_reused()
    {
        _esi.Server.Reply(() => NoStore("1"));
        _esi.Server.Reply(() => NoStore("2"));

        await _esi.Client.GetAsync(EsiFixture.Wallet, TestContext.Current.CancellationToken);
        var second = await _esi.Client.GetAsync(EsiFixture.Wallet, TestContext.Current.CancellationToken);

        Assert.Equal(2, _esi.Server.Requests.Count);
        Assert.Equal("2", second.Body);
        Assert.Null(_esi.Cache.Find(EsiFixture.Wallet.CacheKey));
    }

    [Fact]
    public async Task Max_age_counts_from_the_age_the_response_already_has()
    {
        _esi.Server.Reply(() =>
        {
            var response = Cached("1", maxAgeSeconds: 300);
            response.Headers.Age = TimeSpan.FromSeconds(200);

            return response;
        });

        var result = await _esi.Client.GetAsync(EsiFixture.Wallet, TestContext.Current.CancellationToken);

        Assert.Equal(_esi.Clock.GetUtcNow().AddSeconds(100), result.ExpiresAt);
    }

    [Fact]
    public async Task Expires_is_used_when_there_is_no_max_age()
    {
        var expires = _esi.Clock.GetUtcNow().AddMinutes(5);
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json("1");
            response.Content.Headers.Expires = expires;

            return response;
        });

        var result = await _esi.Client.GetAsync(EsiFixture.Wallet, TestContext.Current.CancellationToken);

        Assert.Equal(expires, result.ExpiresAt);
    }

    [Fact]
    public void A_compatibility_date_in_the_future_is_refused()
    {
        var options = new EsiOptions { CompatibilityDate = new DateOnly(2027, 1, 1) };
        var services = new EsiClientServices(_esi.Cache, new EsiRateGuard(_esi.Blocks, _esi.Clock), _esi.Pacer,
            (_, _) => Task.FromResult(string.Empty), _esi.Clock);

        using var http = new HttpClient();

        Assert.Throws<ArgumentException>(() => new EsiClient(http, options, services));
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private static HttpResponseMessage Cached(
        string body,
        int maxAgeSeconds,
        string? etag = null,
        HttpStatusCode status = HttpStatusCode.OK)
    {
        var response = EsiFixture.Json(body, status);
        response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromSeconds(maxAgeSeconds) };

        if (etag is not null)
        {
            response.Headers.ETag = EntityTagHeaderValue.Parse(etag);
        }

        return response;
    }

    private static HttpResponseMessage NoStore(string body)
    {
        var response = EsiFixture.Json(body);
        response.Headers.CacheControl = new CacheControlHeaderValue { NoStore = true };

        return response;
    }
}
