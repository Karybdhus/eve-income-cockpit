using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Tests.Sync;

public sealed class SyncOrderTests
{
    private static readonly string[] WalletScope = [EsiScopes.Wallet];

    [Fact]
    public async Task Sources_of_a_character_run_in_catalog_order_so_lookups_follow_the_data_they_need()
    {
        var calls = new List<string>();
        var data = Recording("wallet-transactions", calls);
        var names = Recording("transaction-item-types", calls);
        using var sync = new SyncFixture(data, names);
        sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income);

        await sync.RunAsync();

        Assert.Equal(["wallet-transactions", "transaction-item-types"], calls);
    }

    private static ScriptedSource Recording(string id, List<string> calls)
    {
        var source = new ScriptedSource(id, DataModule.Income, WalletScope);
        source.Behaviour = (_, _) =>
        {
            calls.Add(id);
            return Task.FromResult(SyncSourceResult.Complete);
        };

        return source;
    }
}
