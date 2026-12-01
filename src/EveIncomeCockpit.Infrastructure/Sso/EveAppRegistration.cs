namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// The app's registration on developers.eveonline.com. A PKCE client ID is public by design and ships
/// with every copy of the app; the registration's client secret is never used or stored.
/// </summary>
public static class EveAppRegistration
{
    public const string ClientId = "d0d74751ab5844c3b8356192bd7760e3";

    public static SsoOptions Options { get; } = new(ClientId);
}
