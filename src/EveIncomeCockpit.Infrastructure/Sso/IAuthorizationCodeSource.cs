namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Delivers the authorization code of one login. Listening starts when the method is called,
/// so the caller can open the browser afterwards without missing the redirect.
/// </summary>
public interface IAuthorizationCodeSource
{
    Task<string> WaitForCodeAsync(string expectedState, CancellationToken cancellationToken);
}
