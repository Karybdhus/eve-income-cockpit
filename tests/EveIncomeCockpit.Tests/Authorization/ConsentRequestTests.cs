using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.Tests.Authorization;

public sealed class ConsentRequestTests
{
    [Fact]
    public void First_login_requests_identity_only()
    {
        var consent = ConsentRequest.IdentityOnly();

        Assert.Empty(consent.Scopes);
        Assert.Null(consent.BoundCharacterId);
    }

    [Fact]
    public void Enabling_a_module_requests_only_its_scopes_for_a_bound_character()
    {
        var consent = ConsentRequest.ForModule(DataModule.Mining, "90000001", []);

        Assert.Equal([EsiScopes.Mining], consent.Scopes);
        Assert.Equal("90000001", consent.BoundCharacterId);
    }

    [Fact]
    public void Already_granted_scopes_are_kept_so_a_new_token_loses_no_consent()
    {
        var consent = ConsentRequest.ForModule(DataModule.Mining, "90000001", [EsiScopes.Wallet]);

        Assert.Equal([EsiScopes.Mining, EsiScopes.Wallet], consent.Scopes);
    }

    [Fact]
    public void Unknown_granted_scopes_are_never_requested_again()
    {
        var consent = ConsentRequest.ForModule(DataModule.Income, "90000001", ["esi-mail.read_mail.v1"]);

        Assert.Equal([EsiScopes.Wallet], consent.Scopes);
    }

    [Fact]
    public void Module_consent_requires_an_existing_character()
    {
        Assert.Throws<ArgumentException>(() => ConsentRequest.ForModule(DataModule.Income, " ", []));
    }

    [Fact]
    public void Every_module_has_scopes_and_all_scopes_are_known_constants()
    {
        var constants = typeof(EsiScopes).GetFields().Select(field => (string)field.GetValue(null)!).ToHashSet();

        foreach (var module in Enum.GetValues<DataModule>())
        {
            Assert.NotEmpty(ModuleScopes.For(module));
            Assert.All(ModuleScopes.For(module), scope => Assert.Contains(scope, constants));
        }

        Assert.Equal(constants, ModuleScopes.AllKnown().ToHashSet());
    }
}
