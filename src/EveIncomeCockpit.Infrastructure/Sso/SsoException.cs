namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// A login or token problem. Messages never contain tokens, codes or response bodies.
/// A transient problem (SSO down, timeout, no network) passes by itself; any other one needs a new login.
/// </summary>
public sealed class SsoException(string message, bool isTransient = false) : Exception(message)
{
    public bool IsTransient { get; } = isTransient;
}
