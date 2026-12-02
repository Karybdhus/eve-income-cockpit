using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Windows: DPAPI for the current Windows user; the context is used as entropy.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class DpapiTokenCipher : ITokenCipher
{
    public byte[] Protect(byte[] plain, byte[] context)
    {
        return ProtectedData.Protect(plain, context, DataProtectionScope.CurrentUser);
    }

    public byte[] Unprotect(byte[] cipher, byte[] context)
    {
        return ProtectedData.Unprotect(cipher, context, DataProtectionScope.CurrentUser);
    }
}
