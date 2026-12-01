namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// The EVE app registration this build talks to. The client ID of a PKCE app is public, not a secret.
/// The callback must match the registration exactly.
/// </summary>
public sealed record SsoOptions(string ClientId, int CallbackPort = 47821, string CallbackPath = "/callback")
{
    public Uri CallbackUri => new($"http://localhost:{CallbackPort}{CallbackPath}");
}
