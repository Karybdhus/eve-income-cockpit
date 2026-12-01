using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Tests.Sso;

public sealed class AuthorizationUrlTests
{
    private static readonly SsoOptions Options = new("test-client-id");

    [Fact]
    public void Pkce_challenge_is_base64url_sha256_of_the_verifier()
    {
        // Reference value computed independently with Node.js crypto (sha256, base64url).
        var challenge = PkcePair.ChallengeFor("dBjftJeZ4CVP-mB92K27uhbUJU1p1r-wW1gFWFOEjXk");

        Assert.Equal("NPsYzawS-__wqk67X9gyb4dr3JBo3hnlEi5MNyD5jX0", challenge);
    }

    [Fact]
    public void Each_pkce_pair_is_random_and_consistent()
    {
        var first = PkcePair.Create();
        var second = PkcePair.Create();

        Assert.NotEqual(first.Verifier, second.Verifier);
        Assert.Equal(PkcePair.ChallengeFor(first.Verifier), first.Challenge);
    }

    [Fact]
    public void Identity_login_url_carries_pkce_and_no_scope_parameter()
    {
        var url = AuthorizationUrl.Build(Options, ConsentRequest.IdentityOnly(), "state-1", "challenge-1");
        var query = Query(url);

        Assert.Equal("https://login.eveonline.com/v2/oauth/authorize", url.GetLeftPart(UriPartial.Path));
        Assert.Equal("code", query["response_type"]);
        Assert.Equal("test-client-id", query["client_id"]);
        Assert.Equal("http://localhost:47821/callback", query["redirect_uri"]);
        Assert.Equal("state-1", query["state"]);
        Assert.Equal("challenge-1", query["code_challenge"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.False(query.ContainsKey("scope"));
    }

    [Fact]
    public void Module_login_url_requests_exactly_the_consented_scopes()
    {
        var consent = ConsentRequest.ForSelectedModules([DataModule.FeeBasis], "90000001");

        var query = Query(AuthorizationUrl.Build(Options, consent, "state", "challenge"));

        Assert.Equal($"{EsiScopes.Standings} {EsiScopes.Skills}", query["scope"]);
    }

    private static Dictionary<string, string> Query(Uri url)
    {
        return url.Query.TrimStart('?').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
    }
}
