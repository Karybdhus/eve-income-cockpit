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

    [Fact]
    public async Task Incomplete_token_responses_are_rejected()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, """{"access_token":"a","expires_in":1199}""");

        await Assert.ThrowsAsync<SsoException>(() => Client(handler).RefreshAsync("r", CancellationToken.None));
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
}
