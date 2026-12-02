using System.Security.Cryptography;
using System.Text;

using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Encrypts tokens for the current user: DPAPI on Windows, a user-only key file elsewhere (Linux).
/// The character ID is bound into every ciphertext, so it cannot be reused for another character.
/// </summary>
public static class TokenProtector
{
    private const string KeyFileName = "token.key";

    private static readonly Lazy<ITokenCipher> DefaultCipher = new(CreateDefaultCipher);

    public static byte[] Protect(string token, string characterId)
    {
        return Protect(DefaultCipher.Value, token, characterId);
    }

    public static string Unprotect(byte[] cipher, string characterId)
    {
        return Unprotect(DefaultCipher.Value, cipher, characterId);
    }

    public static byte[] Protect(ITokenCipher cipher, string token, string characterId)
    {
        ArgumentNullException.ThrowIfNull(cipher);

        return cipher.Protect(Encoding.UTF8.GetBytes(token), Context(characterId));
    }

    public static string Unprotect(ITokenCipher cipher, byte[] protectedToken, string characterId)
    {
        ArgumentNullException.ThrowIfNull(cipher);

        try
        {
            return Encoding.UTF8.GetString(cipher.Unprotect(protectedToken, Context(characterId)));
        }
        catch (CryptographicException)
        {
            throw new SsoException("Stored token cannot be decrypted for this character.");
        }
    }

    private static ITokenCipher CreateDefaultCipher()
    {
        if (OperatingSystem.IsWindows())
        {
            return new DpapiTokenCipher();
        }

        var folder = Path.GetDirectoryName(DatabasePath.Default())!;

        return new FileKeyTokenCipher(Path.Combine(folder, KeyFileName));
    }

    private static byte[] Context(string characterId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(characterId);

        return Encoding.UTF8.GetBytes("eve-income-cockpit:token:" + characterId);
    }
}
