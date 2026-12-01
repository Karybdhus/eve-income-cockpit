using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.Tests.Authorization;

public sealed class ConsentStatusTests
{
    [Fact]
    public void Matching_selection_and_grant_is_current()
    {
        var status = ConsentStatus.Evaluate([DataModule.Income], [EsiScopes.Wallet]);

        Assert.True(status.IsCurrent);
        Assert.False(status.NeedsGrant);
    }

    [Fact]
    public void A_newly_selected_module_needs_a_grant()
    {
        var status = ConsentStatus.Evaluate([DataModule.Income, DataModule.Mining], [EsiScopes.Wallet]);

        Assert.True(status.NeedsGrant);
        Assert.Equal([DataModule.Mining], status.MissingModules);
    }

    [Fact]
    public void A_deselected_module_leaves_scopes_that_can_be_removed()
    {
        var status = ConsentStatus.Evaluate([DataModule.Income], [EsiScopes.Wallet, EsiScopes.Mining]);

        Assert.False(status.NeedsGrant);
        Assert.False(status.IsCurrent);
        Assert.Equal([EsiScopes.Mining], status.UnusedScopes);
    }
}
