using System.Net;
using System.Net.Http.Headers;

using EveIncomeCockpit.Infrastructure.Esi;

namespace EveIncomeCockpit.Tests.Esi;

public sealed class EsiRateLimitTests : IDisposable
{
    private readonly EsiFixture _esi = new();

    private static EsiRequest Assets => new("/characters/90000001/assets", "char-asset", "90000001");

    [Fact]
    public async Task A_429_pauses_the_group_until_retry_after_without_further_requests()
    {
        _esi.Server.Reply(() => Throttled(retryAfterSeconds: 30));
        _esi.Server.Reply(() => EsiFixture.Json("1"));

        var throttled = await Assert.ThrowsAsync<EsiException>(() => Get(EsiFixture.Wallet));
        var local = await Assert.ThrowsAsync<EsiException>(() => Get(EsiFixture.Wallet));
        _esi.Clock.Advance(TimeSpan.FromSeconds(31));
        await Get(EsiFixture.Wallet);

        Assert.Equal(EsiErrorKind.RateLimited, throttled.Kind);
        Assert.Equal(429, throttled.StatusCode);
        Assert.True(local.IsLocalBlock);
        Assert.Equal(_esi.Clock.GetUtcNow().AddSeconds(-1), local.RetryAt);
        Assert.Equal(2, _esi.Server.Requests.Count);
    }

    [Fact]
    public async Task A_missing_retry_after_waits_sixty_seconds()
    {
        _esi.Server.Reply(() => EsiFixture.Json(string.Empty, HttpStatusCode.TooManyRequests));

        var error = await Assert.ThrowsAsync<EsiException>(() => Get(EsiFixture.Wallet));

        Assert.Equal(_esi.Clock.GetUtcNow().AddSeconds(60), error.RetryAt);
    }

    [Fact]
    public async Task An_exhausted_error_budget_pauses_every_group()
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json(string.Empty, HttpStatusCode.NotFound);
            response.Headers.Add("X-ESI-Error-Limit-Remain", "1");
            response.Headers.Add("X-ESI-Error-Limit-Reset", "40");

            return response;
        });

        await Assert.ThrowsAsync<EsiException>(() => Get(EsiFixture.Wallet));
        var blocked = await Assert.ThrowsAsync<EsiException>(() => Get(Assets));

        Assert.True(blocked.IsLocalBlock);
        Assert.Equal(_esi.Clock.GetUtcNow().AddSeconds(40), blocked.RetryAt);
        Assert.Single(_esi.Server.Requests);
    }

    [Theory]
    [InlineData("20", true)]
    [InlineData("21", false)]
    public async Task The_error_budget_pauses_while_a_fifth_of_it_is_still_left(string remain, bool pauses)
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json("1");
            response.Headers.Add("X-ESI-Error-Limit-Remain", remain);
            response.Headers.Add("X-ESI-Error-Limit-Reset", "30");

            return response;
        });
        _esi.Server.Reply(() => EsiFixture.Json("[]"));

        await Get(EsiFixture.Wallet);
        var next = await Record.ExceptionAsync(() => Get(Assets));

        Assert.Equal(pauses, next is EsiException { IsLocalBlock: true });
    }

    [Fact]
    public async Task A_420_pauses_every_group_because_the_error_limit_applies_to_all_routes()
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json(string.Empty, (HttpStatusCode)420);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(45));

            return response;
        });

        var limited = await Assert.ThrowsAsync<EsiException>(() => Get(EsiFixture.Wallet));
        var blocked = await Assert.ThrowsAsync<EsiException>(() => Get(Assets));

        Assert.Equal(EsiErrorKind.RateLimited, limited.Kind);
        Assert.True(blocked.IsLocalBlock);
        Assert.Equal(_esi.Clock.GetUtcNow().AddSeconds(45), blocked.RetryAt);
        Assert.Single(_esi.Server.Requests);
    }

    [Fact]
    public async Task A_nearly_empty_bucket_pauses_only_its_group_for_the_full_window()
    {
        _esi.Server.Reply(() => WithBucket("1", limit: "150/15m", remaining: 8));
        _esi.Server.Reply(() => EsiFixture.Json("[]"));

        await Get(EsiFixture.Wallet);
        _esi.Cache.Remove(EsiFixture.Wallet.CacheKey);
        var blocked = await Assert.ThrowsAsync<EsiException>(() => Get(EsiFixture.Wallet));
        await Get(Assets);

        Assert.Equal(_esi.Clock.GetUtcNow().AddMinutes(15), blocked.RetryAt);
        Assert.Equal(2, _esi.Server.Requests.Count);
    }

    [Fact]
    public async Task A_bucket_above_the_reserve_does_not_pause()
    {
        _esi.Server.Reply(() => WithBucket("1", limit: "150/15m", remaining: 9));
        _esi.Server.Reply(() => EsiFixture.Json("2"));

        await Get(EsiFixture.Wallet);
        _esi.Cache.Remove(EsiFixture.Wallet.CacheKey);
        var second = await Get(EsiFixture.Wallet);

        Assert.Equal("2", second.Body);
    }

    [Fact]
    public async Task Server_errors_pause_the_group_for_at_least_a_minute()
    {
        _esi.Server.Reply(() => EsiFixture.Json(string.Empty, HttpStatusCode.BadGateway));

        var error = await Assert.ThrowsAsync<EsiException>(() => Get(EsiFixture.Wallet));

        Assert.Equal(EsiErrorKind.Unavailable, error.Kind);
        Assert.Equal(_esi.Clock.GetUtcNow().AddMinutes(1), error.RetryAt);
    }

    [Fact]
    public async Task A_server_retry_date_and_a_longer_existing_pause_are_kept()
    {
        var serverRetry = _esi.Clock.GetUtcNow().AddMinutes(5);
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json(string.Empty, (HttpStatusCode)520);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(serverRetry);

            return response;
        });

        var error = await Assert.ThrowsAsync<EsiException>(() => Get(EsiFixture.Wallet));
        _esi.Blocks.Block(EsiFixture.Wallet.RateKey, _esi.Clock.GetUtcNow().AddMinutes(1));

        Assert.Equal(serverRetry, error.RetryAt);
        Assert.Equal(serverRetry, _esi.Blocks.BlockedUntil(EsiFixture.Wallet.RateKey));
    }

    [Theory]
    [InlineData("150/15m", "abc")]
    [InlineData("garbage", "2")]
    [InlineData("150/15m", "100")]
    public async Task Healthy_or_malformed_budget_headers_do_not_pause(string limit, string remaining)
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json("1");
            response.Headers.TryAddWithoutValidation("X-Ratelimit-Limit", limit);
            response.Headers.TryAddWithoutValidation("X-Ratelimit-Remaining", remaining);
            response.Headers.TryAddWithoutValidation("X-ESI-Error-Limit-Remain", "x");

            return response;
        });
        _esi.Server.Reply(() => EsiFixture.Json("2"));

        await Get(EsiFixture.Wallet);
        _esi.Cache.Remove(EsiFixture.Wallet.CacheKey);
        var second = await Get(EsiFixture.Wallet);

        Assert.Equal("2", second.Body);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Missing_authorization_is_its_own_error_kind(HttpStatusCode status)
    {
        _esi.Server.Reply(() => EsiFixture.Json(string.Empty, status));

        var error = await Assert.ThrowsAsync<EsiException>(() => Get(EsiFixture.Wallet));

        Assert.Equal(EsiErrorKind.AuthorizationMissing, error.Kind);
        Assert.DoesNotContain("token", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_block_only_ever_gets_longer()
    {
        var now = _esi.Clock.GetUtcNow();

        _esi.Blocks.Block("key", now.AddMinutes(10));
        _esi.Blocks.Block("key", now.AddMinutes(2));

        Assert.Equal(now.AddMinutes(10), _esi.Blocks.BlockedUntil("key"));
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private Task<EsiResponse> Get(EsiRequest request)
    {
        return _esi.Client.GetAsync(request, TestContext.Current.CancellationToken);
    }

    private static HttpResponseMessage Throttled(int retryAfterSeconds)
    {
        var response = EsiFixture.Json(string.Empty, HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(retryAfterSeconds));

        return response;
    }

    private static HttpResponseMessage WithBucket(string body, string limit, int remaining)
    {
        var response = EsiFixture.Json(body);
        response.Headers.Add("X-Ratelimit-Limit", limit);
        response.Headers.Add("X-Ratelimit-Remaining", remaining.ToString(System.Globalization.CultureInfo.InvariantCulture));

        return response;
    }
}
