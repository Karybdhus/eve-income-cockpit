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
    public void Granting_requests_the_scopes_of_all_selected_modules_in_one_login()
    {
        var consent = ConsentRequest.ForSelectedModules([DataModule.Mining, DataModule.Income], "90000001");

        Assert.Equal([EsiScopes.Mining, EsiScopes.Wallet], consent.Scopes);
        Assert.Equal("90000001", consent.BoundCharacterId);
    }

    [Fact]
    public void Modules_sharing_a_scope_request_it_once()
    {
        var consent = ConsentRequest.ForSelectedModules([DataModule.Income, DataModule.Contracts], "90000001");

        Assert.Equal([EsiScopes.Contracts, EsiScopes.Wallet], consent.Scopes);
    }

    [Fact]
    public void Without_selected_modules_no_data_scope_is_requested()
    {
        var consent = ConsentRequest.ForSelectedModules([], "90000001");

        Assert.Empty(consent.Scopes);
    }

    [Fact]
    public void Granting_requires_an_existing_character()
    {
        Assert.Throws<ArgumentException>(() => ConsentRequest.ForSelectedModules([DataModule.Income], " "));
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
