using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Tests.Buyback;

/// <summary>Leaves stored secrets readable, so tests can save a Janice key without the operating system's store.</summary>
internal sealed class PlainCipher : ITokenCipher
{
    public byte[] Protect(byte[] plain, byte[] context)
    {
        return plain;
    }

    public byte[] Unprotect(byte[] cipher, byte[] context)
    {
        return cipher;
    }
}
