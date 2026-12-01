using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Tests.Characters;

public sealed class CharacterLoginTests
{
    [Fact]
    public async Task Connecting_asks_ccp_for_identity_only_and_stores_the_character()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = new LoginFixture();
        fixture.NextToken();

        var character = await fixture.Login().ConnectAsync(CancellationToken.None);

        Assert.DoesNotContain("scope=", Assert.Single(fixture.OpenedUrls).Query, StringComparison.Ordinal);
        Assert.Equal("90000001", character.CharacterId);
        Assert.True(character.IsConnected);
        Assert.Empty(character.EnabledModules);
    }

    [Fact]
    public async Task Enabling_a_module_requests_its_scopes_plus_granted_ones_and_records_the_module()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = await ConnectedWithWallet();
        fixture.NextToken(scopes: [EsiScopes.Wallet, EsiScopes.Mining]);

        var character = await fixture.Login().EnableModuleAsync("90000001", DataModule.Mining, CancellationToken.None);

        var scope = Uri.UnescapeDataString(fixture.OpenedUrls[^1].Query.Split("scope=")[1].Split('&')[0]);
        Assert.Equal($"{EsiScopes.Mining} {EsiScopes.Wallet}", scope);
        Assert.Equal([DataModule.Mining], character.EnabledModules);
        Assert.Equal([EsiScopes.Wallet, EsiScopes.Mining], character.GrantedScopes);
    }

    [Fact]
    public async Task Selecting_another_character_at_ccp_is_rejected_and_changes_nothing()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = await ConnectedWithWallet();
        fixture.NextToken(characterId: "90000002", scopes: [EsiScopes.Mining]);

        await Assert.ThrowsAsync<SsoException>(
            () => fixture.Login().EnableModuleAsync("90000001", DataModule.Mining, CancellationToken.None));

        Assert.Null(fixture.Characters.Find("90000002"));
        Assert.Empty(fixture.Characters.Find("90000001")!.EnabledModules);
    }

    [Fact]
    public async Task A_module_is_not_enabled_when_ccp_did_not_grant_its_scopes()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = await ConnectedWithWallet();
        fixture.NextToken(scopes: [EsiScopes.Wallet]);

        await Assert.ThrowsAsync<SsoException>(
            () => fixture.Login().EnableModuleAsync("90000001", DataModule.Mining, CancellationToken.None));

        Assert.Empty(fixture.Characters.Find("90000001")!.EnabledModules);
    }

    [Fact]
    public async Task An_identity_login_does_not_narrow_an_existing_connection()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = await ConnectedWithWallet();
        var tokensBefore = fixture.Characters.LoadTokens("90000001");
        fixture.NextToken();

        await fixture.Login().ConnectAsync(CancellationToken.None);

        Assert.Equal([EsiScopes.Wallet], fixture.Characters.Find("90000001")!.GrantedScopes);
        Assert.Equal(tokensBefore, fixture.Characters.LoadTokens("90000001"));
    }

    [Fact]
    public async Task Enabling_a_module_for_an_unknown_character_is_refused_before_any_login()
    {
        using var fixture = new LoginFixture();

        await Assert.ThrowsAsync<SsoException>(
            () => fixture.Login().EnableModuleAsync("90000001", DataModule.Income, CancellationToken.None));

        Assert.Empty(fixture.OpenedUrls);
    }

    private static async Task<LoginFixture> ConnectedWithWallet()
    {
        var fixture = new LoginFixture();
        fixture.NextToken();
        await fixture.Login().ConnectAsync(CancellationToken.None);
        fixture.NextToken(scopes: [EsiScopes.Wallet]);
        await fixture.Login().EnableModuleAsync("90000001", DataModule.Income, CancellationToken.None);
        fixture.Modules.DisableAll("90000001");

        return fixture;
    }
}
