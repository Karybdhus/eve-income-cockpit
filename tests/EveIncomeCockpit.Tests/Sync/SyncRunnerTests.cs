using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Tests.Sync;

public sealed class SyncRunnerTests : IDisposable
{
    private static readonly string[] WalletScope = [EsiScopes.Wallet];

    private readonly ScriptedSource _journal = new("wallet-journal", DataModule.Income, WalletScope);
    private readonly ScriptedSource _mining = new("mining-ledger", DataModule.Mining, [EsiScopes.Mining]);
    private readonly SyncFixture _sync;

    public SyncRunnerTests()
    {
        _sync = new SyncFixture(_journal, _mining);
    }

    [Fact]
    public async Task Only_connected_characters_and_enabled_modules_are_synced()
    {
        _sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income);
        _sync.AddCharacter("2", connected: false, WalletScope, DataModule.Income);

        await _sync.RunAsync();

        Assert.Equal(["1"], _journal.CalledFor);
        Assert.Equal(0, _mining.Calls);
    }

    [Fact]
    public async Task A_source_without_granted_scope_is_never_called()
    {
        _sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income, DataModule.Mining);

        var runId = await _sync.RunAsync();

        Assert.Equal(0, _mining.Calls);
        Assert.Equal(SyncStepStatus.ScopeMissing, Step(runId, "mining-ledger").Status);
    }

    [Fact]
    public async Task A_complete_success_finishes_the_run_and_records_the_sync_time()
    {
        _sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income);

        await _sync.RunAsync();

        Assert.Null(_sync.Store.OpenRunId());
        Assert.Equal(_sync.Clock.GetUtcNow(), _sync.Store.LastCompleteSync("1"));
    }

    [Fact]
    public async Task Partial_coverage_keeps_the_data_but_is_no_complete_sync()
    {
        _sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income);
        _journal.Behaviour = (_, _) => Task.FromResult(SyncSourceResult.PartialCoverage("3 contract items missing"));

        var runId = await _sync.RunAsync();

        Assert.Equal(SyncStepStatus.Partial, Step(runId, "wallet-journal").Status);
        Assert.Null(_sync.Store.LastCompleteSync("1"));
    }

    [Fact]
    public async Task A_rate_limited_step_waits_for_its_retry_time_and_the_next_run_continues_only_it()
    {
        _sync.AddCharacter("1", connected: true, [EsiScopes.Wallet, EsiScopes.Mining], DataModule.Income, DataModule.Mining);
        var retryAt = _sync.Clock.GetUtcNow().AddMinutes(5);
        _journal.Behaviour = (_, _) => throw new EsiException(EsiErrorKind.RateLimited, "limit", retryAt, 429);

        var firstRun = await _sync.RunAsync();
        await _sync.RunAsync();
        _journal.Behaviour = (_, _) => Task.FromResult(SyncSourceResult.Complete);
        _sync.Clock.Advance(TimeSpan.FromMinutes(6));
        var resumedRun = await _sync.RunAsync();

        Assert.Equal(firstRun, resumedRun);
        Assert.Equal(2, _journal.Calls);
        Assert.Equal(1, _mining.Calls);
        Assert.Null(_sync.Store.OpenRunId());
    }

    // A run continued hours later took the wealth snapshot with assets read at its start (seen in real data, 2026-12-12).
    [Fact]
    public async Task A_run_continued_later_reads_its_old_sources_again_but_not_recent_ones()
    {
        _sync.AddCharacter("1", connected: true, [EsiScopes.Wallet, EsiScopes.Mining], DataModule.Income, DataModule.Mining);
        _journal.Behaviour = (_, _) => throw new EsiException(EsiErrorKind.RateLimited, "limit", _sync.Clock.GetUtcNow().AddMinutes(5), 429);
        await _sync.RunAsync();

        _sync.Clock.Advance(TimeSpan.FromMinutes(10));
        await _sync.RunAsync();
        Assert.Equal(1, _mining.Calls);

        _sync.Clock.Advance(SyncStepRules.ReadStaysCurrent);
        _journal.Behaviour = (_, _) => Task.FromResult(SyncSourceResult.Complete);
        await _sync.RunAsync();

        Assert.Equal(2, _mining.Calls);
        Assert.Null(_sync.Store.OpenRunId());
    }

    [Fact]
    public async Task A_module_enabled_while_a_run_waits_is_synced_by_the_next_start()
    {
        _sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income);
        var retryAt = _sync.Clock.GetUtcNow().AddHours(1);
        _journal.Behaviour = (_, _) => throw new EsiException(EsiErrorKind.RateLimited, "limit", retryAt, 429);
        var firstRun = await _sync.RunAsync();

        _sync.EnableModule("1", DataModule.Mining);
        var secondRun = await _sync.RunAsync();

        Assert.Equal(firstRun, secondRun);
        Assert.Equal(1, _journal.Calls);
        Assert.Equal(SyncStepStatus.ScopeMissing, Step(secondRun, "mining-ledger").Status);

        _sync.GrantScopes("1", [EsiScopes.Wallet, EsiScopes.Mining]);
        await _sync.RunAsync();

        Assert.Equal(1, _mining.Calls);
        Assert.Equal(SyncStepStatus.Success, Step(secondRun, "mining-ledger").Status);
        Assert.Equal(1, _journal.Calls);
    }

    [Fact]
    public async Task The_history_shows_runs_newest_first_and_the_newest_state_of_every_source()
    {
        _sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income);
        await _sync.RunAsync();
        _journal.Behaviour = (_, _) => throw new SyncImportException("not an array");
        _sync.Clock.Advance(TimeSpan.FromHours(1));
        var secondRun = await _sync.RunAsync();

        var history = new SyncHistory(_sync.DatabasePath);
        var state = Assert.Single(history.SourceStates());

        Assert.Equal(2, history.RunCount());
        Assert.Equal(secondRun, history.Latest()!.RunId);
        Assert.Equal(SyncStepStatus.Error, state.Latest.Status);
        Assert.Equal(_sync.Clock.GetUtcNow().AddHours(-1), state.LastSuccessAt);
    }

    [Fact]
    public async Task Each_failure_kind_keeps_its_own_status()
    {
        _sync.AddCharacter("1", connected: true, [EsiScopes.Wallet, EsiScopes.Mining], DataModule.Income, DataModule.Mining);
        _journal.Behaviour = (_, _) => throw new EsiException(EsiErrorKind.AuthorizationMissing, "revoked", null, 403);
        _mining.Behaviour = (_, _) => throw new SyncImportException("not an array");

        var runId = await _sync.RunAsync();

        Assert.Equal(SyncStepStatus.AuthorizationMissing, Step(runId, "wallet-journal").Status);
        Assert.Equal(SyncStepStatus.Error, Step(runId, "mining-ledger").Status);
        Assert.Equal("ImportError", Step(runId, "mining-ledger").ErrorKind);
        Assert.Null(_sync.Store.OpenRunId());
    }

    [Fact]
    public async Task An_unreachable_login_server_makes_the_step_wait_and_the_next_run_resumes_it()
    {
        _sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income);
        _journal.Behaviour = (_, _) => throw new SsoException("EVE SSO could not be reached.", isTransient: true);

        var firstRun = await _sync.RunAsync();
        var waiting = Step(firstRun, "wallet-journal");
        _journal.Behaviour = (_, _) => Task.FromResult(SyncSourceResult.Complete);
        _sync.Clock.Advance(TimeSpan.FromMinutes(2));
        var resumedRun = await _sync.RunAsync();

        Assert.Equal(SyncStepStatus.Error, waiting.Status);
        Assert.Equal("SsoUnavailable", waiting.ErrorKind);
        Assert.NotNull(waiting.RetryAt);
        Assert.Equal(firstRun, resumedRun);
        Assert.Equal(SyncStepStatus.Success, Step(resumedRun, "wallet-journal").Status);
    }

    [Fact]
    public async Task A_rejected_refresh_token_still_asks_for_a_new_login()
    {
        _sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income);
        _journal.Behaviour = (_, _) => throw new SsoException("SSO token request failed with HTTP 400.");

        var runId = await _sync.RunAsync();

        Assert.Equal(SyncStepStatus.AuthorizationMissing, Step(runId, "wallet-journal").Status);
    }

    [Fact]
    public async Task An_unexpected_error_fails_only_its_step_and_is_logged()
    {
        _sync.AddCharacter("1", connected: true, [EsiScopes.Wallet, EsiScopes.Mining], DataModule.Income, DataModule.Mining);
        _journal.Behaviour = (_, _) => throw new InvalidOperationException("bug");

        var runId = await _sync.RunAsync();

        Assert.Equal(SyncStepStatus.Error, Step(runId, "wallet-journal").Status);
        Assert.Equal("Unexpected", Step(runId, "wallet-journal").ErrorKind);
        Assert.Equal(SyncStepStatus.Success, Step(runId, "mining-ledger").Status);
        Assert.IsType<InvalidOperationException>(Assert.Single(_sync.Unexpected));
    }

    [Fact]
    public async Task Steps_running_at_a_restart_are_interrupted_and_continued_by_the_next_run()
    {
        _sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income);
        var runId = _sync.Store.StartRun([new PlannedStep("1", "wallet-journal", SyncStepStatus.Pending)]);
        _sync.Store.UpdateStep(runId, "1", "wallet-journal", new SyncStepUpdate(SyncStepStatus.Running));

        _sync.Store.InterruptRunningSteps();
        var interrupted = Step(runId, "wallet-journal").Status;
        await _sync.RunAsync();

        Assert.Equal(SyncStepStatus.Interrupted, interrupted);
        Assert.Equal(SyncStepStatus.Success, Step(runId, "wallet-journal").Status);
    }

    [Fact]
    public async Task A_second_start_joins_the_running_sync()
    {
        _sync.AddCharacter("1", connected: true, WalletScope, DataModule.Income);
        var release = new TaskCompletionSource<SyncSourceResult>();
        _journal.Behaviour = (_, _) => release.Task;

        var first = _sync.RunAsync();
        var second = _sync.RunAsync();
        release.SetResult(SyncSourceResult.Complete);

        Assert.Same(first, second);
        Assert.Equal(await first, await second);
        Assert.Equal(1, _journal.Calls);
    }

    [Fact]
    public async Task At_most_two_characters_sync_at_the_same_time()
    {
        var running = 0;
        var highest = 0;
        _journal.Behaviour = async (_, token) =>
        {
            highest = Math.Max(highest, Interlocked.Increment(ref running));
            await Task.Delay(30, token);
            Interlocked.Decrement(ref running);

            return SyncSourceResult.Complete;
        };

        for (var id = 1; id <= 4; id++)
        {
            _sync.AddCharacter(id.ToString(System.Globalization.CultureInfo.InvariantCulture), connected: true, WalletScope, DataModule.Income);
        }

        await _sync.RunAsync();

        Assert.Equal(4, _journal.Calls);
        Assert.InRange(highest, 1, SyncRunner.MaxParallelCharacters);
    }

    public void Dispose()
    {
        _sync.Dispose();
    }

    private SyncStep Step(long runId, string sourceId)
    {
        return _sync.Store.Steps(runId).Single(step => step.SourceId == sourceId);
    }
}
