using System.Net;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Characters;

public sealed class CharacterSignOutTests
{
    private static readonly CharacterIdentity Pilot = new("90000001", "Test Pilot", "owner-a", [EsiScopes.Wallet]);
    private static readonly TokenSet Tokens = new("synthetic-access", "synthetic-refresh", new FixedTimeProvider().GetUtcNow());

    [Fact]
    public async Task Disconnecting_revokes_the_refresh_token_at_ccp_and_removes_it_here()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = new LoginFixture();
        fixture.Characters.SaveAuthorization(Pilot, Tokens);
        var ccp = new RevokeEndpoint(HttpStatusCode.OK);

        var revoked = await SignOut(fixture, ccp).DisconnectAsync(Pilot.CharacterId, CancellationToken.None);

        Assert.True(revoked);
        Assert.Equal(["token_type_hint=refresh_token&token=synthetic-refresh&client_id=test-client-id"], ccp.Bodies);
        Assert.Null(fixture.Characters.LoadTokens(Pilot.CharacterId));
        Assert.False(fixture.Characters.Find(Pilot.CharacterId)!.IsConnected);
    }

    [Fact]
    public async Task When_ccp_cannot_be_reached_the_character_is_still_disconnected_here()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = new LoginFixture();
        fixture.Characters.SaveAuthorization(Pilot, Tokens);

        var revoked = await SignOut(fixture, new RevokeEndpoint(null)).DisconnectAllAsync(CancellationToken.None);

        Assert.False(revoked);
        Assert.Null(fixture.Characters.LoadTokens(Pilot.CharacterId));
    }

    private static CharacterSignOut SignOut(LoginFixture fixture, RevokeEndpoint ccp)
    {
        return new CharacterSignOut(fixture.Characters, new TokenClient(new HttpClient(ccp), LoginFixture.Options, fixture.Clock));
    }

    // A null status stands for a network failure.
    private sealed class RevokeEndpoint(HttpStatusCode? status) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));

            return status is { } code ? new HttpResponseMessage(code) : throw new HttpRequestException("offline");
        }
    }
}
