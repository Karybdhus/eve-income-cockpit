using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Tests.Sso;

/// <summary>
/// Signs synthetic EVE-style access tokens with a test key. No real CCP data.
/// </summary>
internal sealed class TestJwt : IDisposable
{
    public const string KeyId = "JWT-Signature-Key";

    private readonly RSA _rsa = RSA.Create(2048);

    public SigningKeys Keys => new(new Dictionary<string, RSAParameters> { [KeyId] = _rsa.ExportParameters(false) });

    public static Dictionary<string, object> ValidClaims(DateTimeOffset now)
    {
        return new Dictionary<string, object>
        {
            ["iss"] = "https://login.eveonline.com",
            ["aud"] = new[] { "test-client-id", "EVE Online" },
            ["exp"] = now.AddMinutes(20).ToUnixTimeSeconds(),
            ["sub"] = "CHARACTER:EVE:90000001",
            ["name"] = "Test Pilot",
            ["owner"] = "owner-hash",
            ["scp"] = new[] { "esi-wallet.read_character_wallet.v1" },
        };
    }

    public string Sign(Dictionary<string, object> claims, string keyId = KeyId, string algorithm = "RS256")
    {
        var header = Encode(new Dictionary<string, object> { ["alg"] = algorithm, ["kid"] = keyId, ["typ"] = "JWT" });
        var payload = Encode(claims);
        var signature = _rsa.SignData(
            Encoding.ASCII.GetBytes(header + "." + payload),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        return header + "." + payload + "." + Base64Url(signature);
    }

    public void Dispose()
    {
        _rsa.Dispose();
    }

    private static string Encode(Dictionary<string, object> value)
    {
        return Base64Url(JsonSerializer.SerializeToUtf8Bytes(value));
    }

    private static string Base64Url(byte[] bytes)
    {
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
