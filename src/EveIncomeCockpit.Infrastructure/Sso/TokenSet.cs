namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Tokens as issued by EVE SSO. Never logged, never shown, stored only encrypted.
/// </summary>
public sealed record TokenSet(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt);
