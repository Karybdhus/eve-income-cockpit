using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Tests.Sso;

public sealed class TokenProtectorTests
{
    [Fact]
    public void A_protected_token_round_trips_for_the_same_character()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "DPAPI is Windows only.");

        var cipher = TokenProtector.Protect("synthetic-refresh-token", "90000001");

        Assert.DoesNotContain("synthetic", System.Text.Encoding.UTF8.GetString(cipher), StringComparison.Ordinal);
        Assert.Equal("synthetic-refresh-token", TokenProtector.Unprotect(cipher, "90000001"));
    }

    [Fact]
    public void A_ciphertext_cannot_be_used_for_another_character()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "DPAPI is Windows only.");

        var cipher = TokenProtector.Protect("synthetic-refresh-token", "90000001");

        Assert.Throws<SsoException>(() => TokenProtector.Unprotect(cipher, "90000002"));
    }
}
