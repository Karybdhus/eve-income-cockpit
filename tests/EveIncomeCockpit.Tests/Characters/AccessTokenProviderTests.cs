using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Tests.Characters;

public sealed class AccessTokenProviderTests
{
    private static readonly CharacterIdentity Pilot = new("90000001", "Test Pilot", "owner-hash", [EsiScopes.Wallet]);

    [Fact]
    public async Task A_token_valid_beyond_the_margin_is_used_without_refreshing()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = new LoginFixture();
        Store(fixture, expiresIn: TimeSpan.FromMinutes(10));

        var token = await Provider(fixture).AccessTokenAsync("90000001", CancellationToken.None);

        Assert.Equal("stored-access", token);
        Assert.Equal(0, fixture.TokenRequests);
    }

    [Fact]
    public async Task A_token_near_expiry_is_refreshed_and_a_verified_scope_loss_is_accepted()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = new LoginFixture();
        Store(fixture, expiresIn: TimeSpan.FromSeconds(30));
        fixture.NextToken(scopes: []);

        var token = await Provider(fixture).AccessTokenAsync("90000001", CancellationToken.None);

        Assert.NotEqual("stored-access", token);
        Assert.Equal(1, fixture.TokenRequests);
        Assert.Empty(fixture.Characters.Find("90000001")!.GrantedScopes);
    }

    [Fact]
    public async Task A_refreshed_token_of_another_owner_disconnects_the_character()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = new LoginFixture();
        Store(fixture, expiresIn: TimeSpan.Zero);
        fixture.NextToken(owner: "someone-else", scopes: [EsiScopes.Wallet]);

        await Assert.ThrowsAsync<SsoException>(
            () => Provider(fixture).AccessTokenAsync("90000001", CancellationToken.None));

        Assert.False(fixture.Characters.Find("90000001")!.IsConnected);
    }

    [Fact]
    public async Task A_disconnected_character_has_no_token()
    {
        using var fixture = new LoginFixture();

        await Assert.ThrowsAsync<SsoException>(
            () => Provider(fixture).AccessTokenAsync("90000001", CancellationToken.None));
    }

    private static void Store(LoginFixture fixture, TimeSpan expiresIn)
    {
        var tokens = new TokenSet("stored-access", "stored-refresh", fixture.Clock.GetUtcNow().Add(expiresIn));
        fixture.Characters.SaveAuthorization(Pilot, tokens);
    }

    private static AccessTokenProvider Provider(LoginFixture fixture)
    {
        return new AccessTokenProvider(fixture.Tokens, fixture.KeysAsync, fixture.Validator, fixture.Characters, fixture.Clock);
    }
}
