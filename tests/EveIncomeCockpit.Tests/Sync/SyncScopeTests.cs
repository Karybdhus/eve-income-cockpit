using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Tests.Sync;

public sealed class SyncScopeTests : IDisposable
{
    private static readonly string[] BothScopes = [EsiScopes.Wallet, EsiScopes.Mining];

    private readonly ScriptedSource _journal = new("wallet-journal", DataModule.Income, [EsiScopes.Wallet]);
    private readonly ScriptedSource _mining = new("mining-ledger", DataModule.Mining, [EsiScopes.Mining]);
    private readonly SyncFixture _sync;

    public SyncScopeTests()
    {
        _sync = new SyncFixture(_journal, _mining);
        _sync.AddCharacter("1", connected: true, BothScopes, DataModule.Income, DataModule.Mining);
        _sync.AddCharacter("2", connected: true, BothScopes, DataModule.Income, DataModule.Mining);
    }

    [Fact]
    public async Task A_wallet_sync_reads_only_the_wallet_of_every_character()
    {
        var runId = await _sync.RunAsync(SyncScope.Of(DataModule.Income));

        Assert.Equal(["1", "2"], _journal.CalledFor.Order());
        Assert.Equal(0, _mining.Calls);
        Assert.All(_sync.Store.Steps(runId), step => Assert.Equal("wallet-journal", step.SourceId));
        Assert.Null(_sync.Store.OpenRunId());
    }

    [Fact]
    public async Task A_narrow_sync_is_no_complete_sync_of_the_character()
    {
        await _sync.RunAsync(SyncScope.Of(DataModule.Income));

        Assert.Null(_sync.Store.LastCompleteSync("1"));

        await _sync.RunAsync(SyncScope.Everything);

        Assert.Equal(_sync.Clock.GetUtcNow(), _sync.Store.LastCompleteSync("1"));
    }

    // A full run waits for the wallet; syncing the mining page must not touch the waiting wallet step.
    [Fact]
    public async Task A_narrow_sync_inside_a_waiting_run_leaves_the_other_modules_to_the_full_sync()
    {
        _journal.Behaviour = (_, _) => throw new EsiException(EsiErrorKind.RateLimited, "limit", _sync.Clock.GetUtcNow().AddMinutes(5), 429);
        var fullRun = await _sync.RunAsync(SyncScope.Everything);
        _sync.Clock.Advance(SyncStepRules.ReadStaysCurrent + TimeSpan.FromMinutes(1));
        _journal.Behaviour = (_, _) => Task.FromResult(SyncSourceResult.Complete);

        var miningRun = await _sync.RunAsync(SyncScope.Of(DataModule.Mining));

        Assert.Equal(fullRun, miningRun);
        Assert.Equal(4, _mining.Calls);
        Assert.Equal(2, _journal.Calls);
        Assert.Equal(fullRun, _sync.Store.OpenRunId());
    }

    public void Dispose()
    {
        _sync.Dispose();
    }
}
