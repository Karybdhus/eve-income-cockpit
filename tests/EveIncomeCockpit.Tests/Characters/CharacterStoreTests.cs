using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Characters;

public sealed class CharacterStoreTests
{
    private static readonly CharacterIdentity Pilot = new("90000001", "Test Pilot", "owner-a", [EsiScopes.Wallet]);
    private static readonly TokenSet Tokens = new("synthetic-access", "synthetic-refresh", new FixedTimeProvider().GetUtcNow());

    [Fact]
    public void Tokens_are_stored_encrypted_and_come_back_unchanged()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = new LoginFixture();

        fixture.Characters.SaveAuthorization(Pilot, Tokens);

        Assert.Equal(Tokens, fixture.Characters.LoadTokens("90000001"));
        Assert.DoesNotContain("synthetic", StoredBytes(fixture.DatabasePath), StringComparison.Ordinal);
    }

    [Fact]
    public void Disconnecting_removes_credentials_but_keeps_the_character_and_its_modules()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = new LoginFixture();
        fixture.Characters.SaveAuthorization(Pilot, Tokens);
        fixture.Modules.Enable("90000001", DataModule.Income);

        fixture.Characters.Disconnect("90000001");

        var record = fixture.Characters.Find("90000001")!;
        Assert.False(record.IsConnected);
        Assert.Null(fixture.Characters.LoadTokens("90000001"));
        Assert.Equal([DataModule.Income], record.EnabledModules);
    }

    [Fact]
    public void A_new_owner_does_not_inherit_the_previous_owners_modules()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Token storage uses DPAPI.");
        using var fixture = new LoginFixture();
        fixture.Characters.SaveAuthorization(Pilot, Tokens);
        fixture.Modules.Enable("90000001", DataModule.Income);

        fixture.Characters.SaveAuthorization(Pilot with { OwnerHash = "owner-b" }, Tokens);

        Assert.Empty(fixture.Characters.Find("90000001")!.EnabledModules);
    }

    // Main file and WAL: a token must not appear in plain text in either.
    private static string StoredBytes(string databasePath)
    {
        var files = new[] { databasePath, databasePath + "-wal" }.Where(File.Exists);

        return string.Concat(files.Select(file => System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(file))));
    }
}
