using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Sso;

public sealed class TokenProtectorTests : IDisposable
{
    private readonly TemporaryDatabase _folder = new();

    public static TheoryData<string> Ciphers()
    {
        return OperatingSystem.IsWindows() ? ["dpapi", "file-key"] : ["file-key"];
    }

    [Theory]
    [MemberData(nameof(Ciphers))]
    public void A_protected_token_round_trips_for_the_same_character(string kind)
    {
        var cipher = Create(kind);

        var protectedToken = TokenProtector.Protect(cipher, "synthetic-refresh-token", "90000001");

        Assert.DoesNotContain("synthetic", System.Text.Encoding.UTF8.GetString(protectedToken), StringComparison.Ordinal);
        Assert.Equal("synthetic-refresh-token", TokenProtector.Unprotect(cipher, protectedToken, "90000001"));
    }

    [Theory]
    [MemberData(nameof(Ciphers))]
    public void A_ciphertext_cannot_be_used_for_another_character(string kind)
    {
        var cipher = Create(kind);

        var protectedToken = TokenProtector.Protect(cipher, "synthetic-refresh-token", "90000001");

        Assert.Throws<SsoException>(() => TokenProtector.Unprotect(cipher, protectedToken, "90000002"));
    }

    [Fact]
    public void The_file_key_is_kept_so_tokens_survive_a_restart()
    {
        var keyPath = Path.Combine(_folder.Folder, "token.key");
        var protectedToken = TokenProtector.Protect(new FileKeyTokenCipher(keyPath), "synthetic", "90000001");

        var afterRestart = TokenProtector.Unprotect(new FileKeyTokenCipher(keyPath), protectedToken, "90000001");

        Assert.Equal("synthetic", afterRestart);
    }

    [Fact]
    public void Only_the_user_can_read_the_file_key()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Unix file permissions only.");
            return;
        }

        var keyPath = Path.Combine(_folder.Folder, "token.key");

        TokenProtector.Protect(new FileKeyTokenCipher(keyPath), "synthetic", "90000001");

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(keyPath));
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private ITokenCipher Create(string kind)
    {
        if (kind == "dpapi" && OperatingSystem.IsWindows())
        {
            return new DpapiTokenCipher();
        }

        return new FileKeyTokenCipher(Path.Combine(_folder.Folder, "token.key"));
    }
}
