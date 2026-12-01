using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Encrypts tokens for the current Windows user (DPAPI). The character ID is mixed in as entropy,
/// so a ciphertext cannot be reused for another character.
/// </summary>
public static class TokenProtector
{
    [SupportedOSPlatformGuard("windows")]
    private static bool IsSupported => OperatingSystem.IsWindows();

    public static byte[] Protect(string token, string characterId)
    {
        if (!IsSupported)
        {
            throw Unsupported();
        }

        var plain = Encoding.UTF8.GetBytes(token);

        return ProtectedData.Protect(plain, Entropy(characterId), DataProtectionScope.CurrentUser);
    }

    public static string Unprotect(byte[] cipher, string characterId)
    {
        if (!IsSupported)
        {
            throw Unsupported();
        }

        try
        {
            var plain = ProtectedData.Unprotect(cipher, Entropy(characterId), DataProtectionScope.CurrentUser);

            return Encoding.UTF8.GetString(plain);
        }
        catch (CryptographicException)
        {
            throw new SsoException("Stored token cannot be decrypted for this character.");
        }
    }

    private static byte[] Entropy(string characterId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(characterId);

        return Encoding.UTF8.GetBytes("eve-income-cockpit:token:" + characterId);
    }

    private static PlatformNotSupportedException Unsupported()
    {
        return new PlatformNotSupportedException("Token encryption currently requires Windows.");
    }
}
