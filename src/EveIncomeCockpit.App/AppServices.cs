using System.Diagnostics;
using System.Reflection;

using EveIncomeCockpit.App.Assets;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App;

/// <summary>
/// Composition root: creates the long-lived services once at startup.
/// </summary>
public sealed class AppServices : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly SigningKeyCache _signingKeys;

    public AppServices(string databasePath, TimeProvider timeProvider)
    {
        DatabasePath = databasePath;
        Clock = timeProvider;
        Migrator = new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(timeProvider));
        _httpClient = CreateHttpClient();
        _signingKeys = new SigningKeyCache(_httpClient, timeProvider);

        var options = EveAppRegistration.Options;
        var tokens = new TokenClient(_httpClient, options, timeProvider);
        var validator = new AccessTokenValidator(options, timeProvider);

        Settings = new AppSettingsStore(databasePath, timeProvider);
        Characters = new CharacterStore(databasePath, timeProvider);
        Modules = new CharacterModuleStore(databasePath, timeProvider);
        Login = new CharacterLogin(new CharacterLoginServices(
            options,
            new LoopbackCallback(options),
            OpenInBrowser,
            tokens,
            _signingKeys.GetAsync,
            validator,
            Characters,
            Modules));
        Esi = CreateEsiClient(databasePath, timeProvider, new AccessTokenProvider(
            tokens, _signingKeys.GetAsync, validator, Characters, timeProvider));
        Wallet = new WalletStore(databasePath);
        Wealth = new AssetModuleStores(Wallet, new AssetStore(databasePath), new MarketOrderStore(databasePath),
            new PriceStore(databasePath), new ItemTypeStore(databasePath), new LocationNameStore(databasePath),
            new WealthStore(databasePath));
        Assignments = new AssignmentStore(databasePath, timeProvider);
        SyncSources = SyncSourceCatalog.Create(Wealth, timeProvider);
        SyncRuns = new SyncRunStore(databasePath, timeProvider);
        SyncReadiness = new SyncReadiness(new EsiCacheStore(databasePath), new EsiRateBlockStore(databasePath), timeProvider);
        Sync = CreateSyncRunner(timeProvider);
        IncomeReport = new IncomeReport(Wallet, Characters, Assignments, SyncRuns, timeProvider);
        WealthReport = new WealthReport(Wealth, Characters, timeProvider);
    }

    public string DatabasePath { get; }

    public TimeProvider Clock { get; }

    public DatabaseMigrator Migrator { get; }

    public AppSettingsStore Settings { get; }

    public CharacterStore Characters { get; }

    public CharacterModuleStore Modules { get; }

    public CharacterLogin Login { get; }

    public EsiClient Esi { get; }

    public SyncRunStore SyncRuns { get; }

    public SyncReadiness SyncReadiness { get; }

    public SyncRunner Sync { get; }

    public WalletStore Wallet { get; }

    public AssetModuleStores Wealth { get; }

    public AssignmentStore Assignments { get; }

    public IncomeReport IncomeReport { get; }

    public WealthReport WealthReport { get; }

    public IReadOnlyList<ISyncSource> SyncSources { get; }

    public void Dispose()
    {
        _signingKeys.Dispose();
        _httpClient.Dispose();
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        EsiUserAgent.Apply(client.DefaultRequestHeaders, AppVersion());

        return client;
    }

    private EsiClient CreateEsiClient(string databasePath, TimeProvider timeProvider, AccessTokenProvider tokens)
    {
        var options = new EsiOptions();
        var services = new EsiClientServices(
            new EsiCacheStore(databasePath),
            new EsiRateGuard(new EsiRateBlockStore(databasePath), timeProvider),
            new EsiPacer(options.ContractSpacing, timeProvider),
            tokens.AccessTokenAsync,
            timeProvider);

        return new EsiClient(_httpClient, options, services);
    }

    private SyncRunner CreateSyncRunner(TimeProvider timeProvider)
    {
        var sources = SyncSources;

        return new SyncRunner(new SyncRunnerServices(
            SyncRuns,
            new SyncPlanner(Characters, sources),
            new SyncStepExecutor(SyncRuns),
            sources,
            Esi,
            new EsiPageReader(Esi),
            timeProvider));
    }

    /// <summary>The app version without the build metadata (+commit hash) the SDK appends.</summary>
    public static string Version => AppVersion();

    private static string AppVersion()
    {
        var version = typeof(AppServices).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";

        return version.Split('+')[0];
    }

    private static void OpenInBrowser(Uri url)
    {
        using var process = Process.Start(new ProcessStartInfo(url.ToString()) { UseShellExecute = true });
    }
}
