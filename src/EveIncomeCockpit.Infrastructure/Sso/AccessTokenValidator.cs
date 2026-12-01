using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Verifies an EVE SSO access token (JWT): RS256 signature with CCP's key, issuer, both audiences,
/// expiry and character claims. Only a verified token yields a <see cref="CharacterIdentity"/>.
/// </summary>
public sealed partial class AccessTokenValidator(SsoOptions options, TimeProvider timeProvider)
{
    public CharacterIdentity Validate(string accessToken, SigningKeys keys)
    {
        var parts = accessToken.Split('.');

        if (parts.Length != 3)
        {
            throw new SsoException("Access token is not a JWT.");
        }

        using var header = ParseSegment(parts[0]);
        VerifySignature(parts, header.RootElement, keys);

        using var payload = ParseSegment(parts[1]);
        VerifyIssuerAndAudience(payload.RootElement);
        VerifyExpiry(payload.RootElement);

        return Identity(payload.RootElement);
    }

    private static JsonDocument ParseSegment(string segment)
    {
        try
        {
            return JsonDocument.Parse(Base64Url.Decode(segment));
        }
        catch (Exception error) when (error is FormatException or JsonException)
        {
            throw new SsoException("Access token is malformed.");
        }
    }

    private static void VerifySignature(string[] parts, JsonElement header, SigningKeys keys)
    {
        var keyId = JwtClaims.String(header, "kid") ?? "";

        if (JwtClaims.String(header, "alg") != "RS256" || !keys.TryGet(keyId, out var key))
        {
            throw new SsoException("Access token uses an unknown signing key.");
        }

        using var rsa = RSA.Create(key);
        var signedData = Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]);
        var signature = DecodeSignature(parts[2]);

        if (!rsa.VerifyData(signedData, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
        {
            throw new SsoException("Access token signature is invalid.");
        }
    }

    private static byte[] DecodeSignature(string segment)
    {
        try
        {
            return Base64Url.Decode(segment);
        }
        catch (FormatException)
        {
            throw new SsoException("Access token is malformed.");
        }
    }

    private void VerifyIssuerAndAudience(JsonElement payload)
    {
        if (!SsoEndpoints.AcceptedIssuers.Contains(JwtClaims.String(payload, "iss")))
        {
            throw new SsoException("Access token issuer is not EVE SSO.");
        }

        var audiences = JwtClaims.StringList(payload, "aud");

        if (!audiences.Contains(options.ClientId) || !audiences.Contains(SsoEndpoints.RequiredAudience))
        {
            throw new SsoException("Access token audience does not match this app.");
        }
    }

    private void VerifyExpiry(JsonElement payload)
    {
        var hasExpiry = payload.TryGetProperty("exp", out var expiry) && expiry.TryGetInt64(out _);

        if (!hasExpiry || DateTimeOffset.FromUnixTimeSeconds(expiry.GetInt64()) <= timeProvider.GetUtcNow())
        {
            throw new SsoException("Access token is expired.");
        }
    }

    private static CharacterIdentity Identity(JsonElement payload)
    {
        var subject = CharacterSubject().Match(JwtClaims.String(payload, "sub") ?? "");
        var name = JwtClaims.String(payload, "name");
        var owner = JwtClaims.String(payload, "owner");

        if (!subject.Success || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(owner))
        {
            throw new SsoException("Access token does not identify a character.");
        }

        return new CharacterIdentity(subject.Groups[1].Value, name, owner, JwtClaims.StringList(payload, "scp"));
    }

    [GeneratedRegex(@"^CHARACTER:EVE:(\d+)$")]
    private static partial Regex CharacterSubject();
}
