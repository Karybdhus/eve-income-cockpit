using System.Text.Json;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Sync;

/// <summary>
/// A sync runner over a migrated temporary database with scripted sources. ESI is never called.
/// </summary>
internal sealed class SyncFixture : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly HttpClient _http = new();

    public SyncFixture(params ISyncSource[] sources)
    {
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(Clock)).Migrate(_database.FilePath);

        Characters = new CharacterStore(_database.FilePath, Clock);
        Store = new SyncRunStore(_database.FilePath, Clock);
        Sources = sources;

        var esi = CreateEsiClient();
        Runner = new SyncRunner(new SyncRunnerServices(
            Store, new SyncPlanner(Characters, sources), new SyncStepExecutor(Store, Clock, (context, error) => Unexpected.Add(error)), sources, esi, new EsiPageReader(esi), Clock));
    }

    public ManualClock Clock { get; } = new();

    /// <summary>Errors the executor reported to the error log.</summary>
    public List<Exception> Unexpected { get; } = [];

    public string DatabasePath => _database.FilePath;

    public CharacterStore Characters { get; }

    public SyncRunStore Store { get; }

    public IReadOnlyList<ISyncSource> Sources { get; }

    public SyncRunner Runner { get; }

    /// <summary>Adds a character directly, as if CCP had granted these scopes and the modules were enabled.</summary>
    public void AddCharacter(string characterId, bool connected, string[] scopes, params DataModule[] modules)
    {
        var scopeJson = JsonSerializer.Serialize(scopes).Replace("'", "''", StringComparison.Ordinal);

        _database.Execute(
            $"INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + $"VALUES ('{characterId}', 'Pilot {characterId}', 'owner', '{scopeJson}', {(connected ? 1 : 0)}, '2026-12-01T00:00:00Z');");

        foreach (var module in modules)
        {
            _database.Execute($"INSERT INTO character_modules VALUES ('{characterId}', '{module}', '2026-12-01T00:00:00Z');");
        }
    }

    /// <summary>Enables a module later, as the user does on the characters page.</summary>
    public void EnableModule(string characterId, DataModule module)
    {
        _database.Execute($"INSERT INTO character_modules VALUES ('{characterId}', '{module}', '2026-12-02T00:00:00Z');");
    }

    /// <summary>Replaces the granted scopes, as a new login with more permissions does.</summary>
    public void GrantScopes(string characterId, string[] scopes)
    {
        var scopeJson = JsonSerializer.Serialize(scopes).Replace("'", "''", StringComparison.Ordinal);
        _database.Execute($"UPDATE characters SET granted_scopes = '{scopeJson}' WHERE character_id = '{characterId}';");
    }

    public Task<long> RunAsync()
    {
        return Runner.RunAsync(TestContext.Current.CancellationToken);
    }

    public Task<long> RunAsync(SyncScope scope)
    {
        return Runner.RunAsync(scope, TestContext.Current.CancellationToken);
    }

    public void Dispose()
    {
        _http.Dispose();
        _database.Dispose();
    }

    private EsiClient CreateEsiClient()
    {
        var options = new EsiOptions();
        var services = new EsiClientServices(
            new EsiCacheStore(_database.FilePath),
            new EsiRateGuard(new EsiRateBlockStore(_database.FilePath), Clock),
            new EsiPacer(options.ContractSpacing, Clock, (_, _) => Task.CompletedTask),
            (_, _) => Task.FromResult(string.Empty),
            Clock);

        return new EsiClient(_http, options, services);
    }
}

/// <summary>
/// A source whose behaviour the test decides per call.
/// </summary>
internal sealed class ScriptedSource(string id, DataModule module, string[] scopes) : ISyncSource
{
    private int _calls;

    public string Id { get; } = id;

    public DataModule OwningModule { get; } = module;

    public IReadOnlyList<string> RequiredScopes { get; } = scopes;

    public Func<SyncSourceContext, CancellationToken, Task<SyncSourceResult>> Behaviour { get; set; } =
        (_, _) => Task.FromResult(SyncSourceResult.Complete);

    public List<string> CalledFor { get; } = [];

    public int Calls => _calls;

    public Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        Interlocked.Increment(ref _calls);

        lock (CalledFor)
        {
            CalledFor.Add(context.CharacterId);
        }

        return Behaviour(context, cancellationToken);
    }
}
