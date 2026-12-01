namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// A login or token problem. Messages never contain tokens, codes or response bodies.
/// </summary>
public sealed class SsoException(string message) : Exception(message);
