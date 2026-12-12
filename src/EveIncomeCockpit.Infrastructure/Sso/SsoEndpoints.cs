namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// EVE SSO v2 endpoints and the values the issued tokens must carry.
/// </summary>
public static class SsoEndpoints
{
    public static Uri Authorize { get; } = new("https://login.eveonline.com/v2/oauth/authorize");

    public static Uri Token { get; } = new("https://login.eveonline.com/v2/oauth/token");

    public static Uri Revoke { get; } = new("https://login.eveonline.com/v2/oauth/revoke");

    public static Uri Jwks { get; } = new("https://login.eveonline.com/oauth/jwks");

    public static IReadOnlyList<string> AcceptedIssuers { get; } = ["https://login.eveonline.com", "login.eveonline.com"];

    public const string RequiredAudience = "EVE Online";
}
