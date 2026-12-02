namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Encrypts token bytes for the current user. The context binds a ciphertext to one character,
/// so it cannot be reused for another. Unprotect throws a CryptographicException on any mismatch.
/// </summary>
public interface ITokenCipher
{
    byte[] Protect(byte[] plain, byte[] context);

    byte[] Unprotect(byte[] cipher, byte[] context);
}
