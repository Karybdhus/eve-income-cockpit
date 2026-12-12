using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Exchanges authorization codes and refresh tokens at EVE SSO (public PKCE client, no secret).
/// </summary>
public sealed class TokenClient(HttpClient httpClient, SsoOptions options, TimeProvider timeProvider)
{
    public Task<TokenSet> ExchangeCodeAsync(string code, string codeVerifier, CancellationToken cancellationToken)
    {
        return RequestAsync(
            new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["client_id"] = options.ClientId,
                ["code_verifier"] = codeVerifier,
            },
            cancellationToken);
    }

    public Task<TokenSet> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        return RequestAsync(
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken,
                ["client_id"] = options.ClientId,
            },
            cancellationToken);
    }

    /// <summary>Tells EVE SSO to drop the refresh token, so the app's access ends at CCP and not only on this machine.</summary>
    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["token_type_hint"] = "refresh_token",
            ["token"] = refreshToken,
            ["client_id"] = options.ClientId,
        });
        using var response = await httpClient.PostAsync(SsoEndpoints.Revoke, content, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            throw new SsoException($"SSO revoke request failed with HTTP {(int)response.StatusCode}.");
        }
    }

    private async Task<TokenSet> RequestAsync(Dictionary<string, string> form, CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(form);
        using var response = await httpClient.PostAsync(SsoEndpoints.Token, content, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            // Status only: SSO error bodies can echo request details.
            throw new SsoException($"SSO token request failed with HTTP {(int)response.StatusCode}.");
        }

        var body = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken).ConfigureAwait(false);

        return ToTokenSet(body);
    }

    private TokenSet ToTokenSet(TokenResponse? body)
    {
        if (body is null || string.IsNullOrEmpty(body.AccessToken) || string.IsNullOrEmpty(body.RefreshToken)
            || body.ExpiresIn <= 0)
        {
            throw new SsoException("SSO token response is incomplete.");
        }

        return new TokenSet(body.AccessToken, body.RefreshToken, timeProvider.GetUtcNow().AddSeconds(body.ExpiresIn));
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("refresh_token")] string? RefreshToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}
