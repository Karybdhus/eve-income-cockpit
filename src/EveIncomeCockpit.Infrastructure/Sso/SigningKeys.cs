using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Serialization;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// CCP's public RS256 signing keys by key ID, loaded from the JWKS endpoint.
/// </summary>
public sealed class SigningKeys(IReadOnlyDictionary<string, RSAParameters> keysById)
{
    public bool TryGet(string keyId, out RSAParameters key)
    {
        return keysById.TryGetValue(keyId, out key);
    }

    public static async Task<SigningKeys> LoadAsync(HttpClient httpClient, CancellationToken cancellationToken)
    {
        var document = await httpClient
            .GetFromJsonAsync<JwksDocument>(SsoEndpoints.Jwks, cancellationToken)
            .ConfigureAwait(false);

        return FromDocument(document);
    }

    private static SigningKeys FromDocument(JwksDocument? document)
    {
        var keys = (document?.Keys ?? [])
            .Where(key => key is { KeyType: "RSA", Algorithm: "RS256", KeyId: not null, Modulus: not null, Exponent: not null })
            .ToDictionary(key => key.KeyId!, ToParameters, StringComparer.Ordinal);

        return keys.Count > 0 ? new SigningKeys(keys) : throw new SsoException("SSO signing keys are missing.");
    }

    private static RSAParameters ToParameters(JsonWebKey key)
    {
        return new RSAParameters
        {
            Modulus = Base64Url.Decode(key.Modulus!),
            Exponent = Base64Url.Decode(key.Exponent!),
        };
    }

    private sealed record JwksDocument([property: JsonPropertyName("keys")] JsonWebKey[]? Keys);

    private sealed record JsonWebKey(
        [property: JsonPropertyName("kty")] string? KeyType,
        [property: JsonPropertyName("alg")] string? Algorithm,
        [property: JsonPropertyName("kid")] string? KeyId,
        [property: JsonPropertyName("n")] string? Modulus,
        [property: JsonPropertyName("e")] string? Exponent);
}
