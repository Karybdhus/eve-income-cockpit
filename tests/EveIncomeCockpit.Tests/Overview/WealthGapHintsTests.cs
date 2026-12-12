using EveIncomeCockpit.App.Overview;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Characters;

namespace EveIncomeCockpit.Tests.Overview;

public sealed class WealthGapHintsTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_character_without_the_assets_permission_is_named_and_leads_to_the_characters()
    {
        var character = Character("1", "Alpha", [EsiScopes.Wallet, EsiScopes.MarketOrders]);

        var hint = Assert.Single(WealthGapHints.Of(Total(new WealthSnapshot("1", At, 10m, null, 0m, 0m)), [character]));

        Assert.Contains("Alpha", hint.Text, StringComparison.Ordinal);
        Assert.Equal(HintTarget.Characters, hint.Target);
        Assert.Equal(WealthGapCause.MissingPermission, WealthGapHints.CauseOf(character, [WealthPart.Assets]));
    }

    [Fact]
    public void A_part_not_read_despite_its_permission_leads_to_the_sync()
    {
        var character = Character("1", "Alpha", [EsiScopes.Wallet, EsiScopes.Assets, EsiScopes.MarketOrders]);

        var hint = Assert.Single(WealthGapHints.Of(Total(new WealthSnapshot("1", At, null, null, 0m, 0m)), [character]));

        Assert.Equal(HintTarget.Sync, hint.Target);
        Assert.Equal(WealthGapCause.NotRead, WealthGapHints.CauseOf(character, [WealthPart.Wallet, WealthPart.Assets]));
    }

    [Fact]
    public void A_logged_out_character_or_a_switched_off_module_comes_before_the_permission()
    {
        var loggedOut = Character("1", "Alpha", []) with { IsConnected = false };
        var moduleOff = Character("2", "Beta", []) with { EnabledModules = [DataModule.Income] };

        Assert.Equal(WealthGapCause.LoggedOut, WealthGapHints.CauseOf(loggedOut, [WealthPart.Assets]));
        Assert.Equal(WealthGapCause.ModuleOff, WealthGapHints.CauseOf(moduleOff, [WealthPart.Assets]));
    }

    [Fact]
    public void Complete_and_removed_characters_get_no_hint()
    {
        var total = Total(new WealthSnapshot("1", At, 10m, null, 0m, 0m), new WealthSnapshot("2", At, null, null, null, null));

        var hints = WealthGapHints.Of(total, [Character("1", "Alpha", [EsiScopes.Wallet, EsiScopes.Assets, EsiScopes.MarketOrders])]);

        Assert.Single(hints);
    }

    private static WealthTotal Total(params WealthSnapshot[] snapshots)
    {
        return WealthTotal.Combine(snapshots);
    }

    private static CharacterRecord Character(string id, string name, IReadOnlyList<string> scopes)
    {
        return new CharacterRecord(id, name, "owner", scopes, IsConnected: true, At, [DataModule.Assets]);
    }
}
