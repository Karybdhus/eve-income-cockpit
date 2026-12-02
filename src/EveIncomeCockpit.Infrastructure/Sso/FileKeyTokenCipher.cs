using System.Security.Cryptography;

namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// Linux and other systems without DPAPI: AES-256-GCM with a random per-user key in a file that only
/// the user can read (mode 600), next to the database. The context is authenticated data.
/// This protects tokens in a copied database or backup, not against malware running as the same user.
/// </summary>
public sealed class FileKeyTokenCipher(string keyPath) : ITokenCipher
{
    private const byte FormatVersion = 1;
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly Lazy<byte[]> _key = new(() => LoadOrCreateKey(keyPath));

    public byte[] Protect(byte[] plain, byte[] context)
    {
        ArgumentNullException.ThrowIfNull(plain);

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var cipher = new byte[plain.Length];
        var tag = new byte[TagSize];

        using (var aes = new AesGcm(_key.Value, TagSize))
        {
            aes.Encrypt(nonce, plain, cipher, tag, context);
        }

        return [FormatVersion, .. nonce, .. tag, .. cipher];
    }

    public byte[] Unprotect(byte[] cipher, byte[] context)
    {
        ArgumentNullException.ThrowIfNull(cipher);

        if (cipher.Length < 1 + NonceSize + TagSize || cipher[0] != FormatVersion)
        {
            throw new CryptographicException("Unknown token format.");
        }

        var nonce = cipher.AsSpan(1, NonceSize);
        var tag = cipher.AsSpan(1 + NonceSize, TagSize);
        var data = cipher.AsSpan(1 + NonceSize + TagSize);
        var plain = new byte[data.Length];

        using var aes = new AesGcm(_key.Value, TagSize);
        aes.Decrypt(nonce, data, tag, plain, context);

        return plain;
    }

    private static byte[] LoadOrCreateKey(string keyPath)
    {
        if (File.Exists(keyPath))
        {
            var stored = File.ReadAllBytes(keyPath);

            return stored.Length == KeySize ? stored : throw new CryptographicException("Token key file is damaged.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(keyPath)!);

        var key = RandomNumberGenerator.GetBytes(KeySize);
        WriteOwnerOnly(keyPath, key);

        return key;
    }

    // The file is created with owner-only permissions before any key byte is written.
    private static void WriteOwnerOnly(string keyPath, byte[] key)
    {
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };

        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        using var stream = new FileStream(keyPath, options);
        stream.Write(key);
    }
}
