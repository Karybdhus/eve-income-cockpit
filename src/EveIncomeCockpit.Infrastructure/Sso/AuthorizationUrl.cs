using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Builds the browser URL for one login. Scopes come only from a <see cref="ConsentRequest"/>.
/// </summary>
public static class AuthorizationUrl
{
    public static Uri Build(SsoOptions options, ConsentRequest consent, string state, string codeChallenge)
    {
        var query = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = options.ClientId,
            ["redirect_uri"] = options.CallbackUri.ToString(),
            ["state"] = state,
            ["code_challenge"] = codeChallenge,
            ["code_challenge_method"] = "S256",
        };

        if (consent.Scopes.Count > 0)
        {
            query["scope"] = string.Join(' ', consent.Scopes);
        }

        return new UriBuilder(SsoEndpoints.Authorize) { Query = Encode(query) }.Uri;
    }

    private static string Encode(Dictionary<string, string> query)
    {
        return string.Join('&', query.Select(pair => $"{pair.Key}={Uri.EscapeDataString(pair.Value)}"));
    }
}
