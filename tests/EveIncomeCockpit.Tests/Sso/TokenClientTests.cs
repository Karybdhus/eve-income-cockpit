using System.Net;
using System.Text;

using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Sso;

public sealed class TokenClientTests
{
    private const string TokenJson =
        """{"access_token":"synthetic-access","refresh_token":"synthetic-refresh","expires_in":1199}""";

    [Fact]
    public async Task Code_exchange_posts_a_public_pkce_request_without_secret()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, TokenJson);
        var client = Client(handler);

        var tokens = await client.ExchangeCodeAsync("code-1", "verifier-1", CancellationToken.None);

        Assert.Equal("https://login.eveonline.com/v2/oauth/token", handler.RequestUri?.ToString());
        Assert.Equal("grant_type=authorization_code&code=code-1&client_id=test-client-id&code_verifier=verifier-1", handler.Body);
        Assert.Null(handler.Authorization);
        Assert.Equal("synthetic-access", tokens.AccessToken);
        Assert.Equal(new FixedTimeProvider().GetUtcNow().AddSeconds(1199), tokens.ExpiresAt);
    }

    [Fact]
    public async Task Refresh_sends_the_refresh_token_and_client_id()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, TokenJson);

        await Client(handler).RefreshAsync("refresh-1", CancellationToken.None);

        Assert.Equal("grant_type=refresh_token&refresh_token=refresh-1&client_id=test-client-id", handler.Body);
    }

    [Fact]
    public async Task Errors_report_the_status_only_and_never_the_response_body()
    {
        var handler = new RecordingHandler(HttpStatusCode.BadRequest, """{"error":"invalid_grant","echo":"refresh-1"}""");

        var error = await Assert.ThrowsAsync<SsoException>(
            () => Client(handler).RefreshAsync("refresh-1", CancellationToken.None));

        Assert.Equal("SSO token request failed with HTTP 400.", error.Message);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadGateway, true)]
    [InlineData(HttpStatusCode.TooManyRequests, true)]
    [InlineData(HttpStatusCode.BadRequest, false)]
    [InlineData(HttpStatusCode.Unauthorized, false)]
    public async Task Only_server_trouble_and_throttling_count_as_transient(HttpStatusCode status, bool transient)
    {
        var handler = new RecordingHandler(status, "");

        var error = await Assert.ThrowsAsync<SsoException>(() => Client(handler).RefreshAsync("r", CancellationToken.None));

        Assert.Equal(transient, error.IsTransient);
    }

    [Fact]
    public async Task A_dropped_connection_is_a_transient_sso_error()
    {
        using var http = new HttpClient(new FailingHandler());
        var client = new TokenClient(http, new SsoOptions("test-client-id"), new FixedTimeProvider());

        var error = await Assert.ThrowsAsync<SsoException>(() => client.RefreshAsync("r", CancellationToken.None));

        Assert.True(error.IsTransient);
    }

    [Fact]
    public async Task Incomplete_token_responses_are_rejected()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, """{"access_token":"a","expires_in":1199}""");

        await Assert.ThrowsAsync<SsoException>(() => Client(handler).RefreshAsync("r", CancellationToken.None));
    }

    [Fact]
    public async Task Revoke_posts_the_refresh_token_with_its_hint_and_the_client_id()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, "");

        await Client(handler).RevokeAsync("refresh-1", CancellationToken.None);

        Assert.Equal("https://login.eveonline.com/v2/oauth/revoke", handler.RequestUri?.ToString());
        Assert.Equal("token_type_hint=refresh_token&token=refresh-1&client_id=test-client-id", handler.Body);
    }

    [Fact]
    public async Task A_refused_revoke_reports_the_status_only()
    {
        var handler = new RecordingHandler(HttpStatusCode.BadRequest, """{"echo":"refresh-1"}""");

        var error = await Assert.ThrowsAsync<SsoException>(() => Client(handler).RevokeAsync("refresh-1", CancellationToken.None));

        Assert.Equal("SSO revoke request failed with HTTP 400.", error.Message);
    }

    private static TokenClient Client(RecordingHandler handler)
    {
        return new TokenClient(new HttpClient(handler), new SsoOptions("test-client-id"), new FixedTimeProvider());
    }

    private sealed class RecordingHandler(HttpStatusCode status, string responseBody) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        public string? Body { get; private set; }

        public string? Authorization { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            Authorization = request.Headers.Authorization?.ToString();
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

            return new HttpResponseMessage(status)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json"),
            };
        }
    }

    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            throw new HttpRequestException("connection refused");
        }
    }
}
