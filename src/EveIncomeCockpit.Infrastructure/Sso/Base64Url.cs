namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Base64url without padding, as used by PKCE and JWT.
/// </summary>
internal static class Base64Url
{
    public static string Encode(ReadOnlySpan<byte> bytes)
    {
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static byte[] Decode(string text)
    {
        var base64 = text.Replace('-', '+').Replace('_', '/');
        var padding = (4 - (base64.Length % 4)) % 4;

        return Convert.FromBase64String(base64 + new string('=', padding));
    }
}
