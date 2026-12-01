using System.Security.Cryptography;
using System.Text;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// PKCE verifier and its S256 challenge (RFC 7636).
/// </summary>
public sealed record PkcePair(string Verifier, string Challenge)
{
    public static PkcePair Create()
    {
        var verifier = Base64Url.Encode(RandomNumberGenerator.GetBytes(32));

        return new PkcePair(verifier, ChallengeFor(verifier));
    }

    public static string ChallengeFor(string verifier)
    {
        return Base64Url.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
    }
}
