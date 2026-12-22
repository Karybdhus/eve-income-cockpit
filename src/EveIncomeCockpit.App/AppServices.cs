using System.Reflection;

using EveIncomeCockpit.App.Assets;
using EveIncomeCockpit.App.Buyback;
using EveIncomeCockpit.App.Colonies;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Corporation;
using EveIncomeCockpit.App.Diagnostics;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Incursions;
using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.App.Loyalty;
using EveIncomeCockpit.App.Mining;
using EveIncomeCockpit.App.Overview;
using EveIncomeCockpit.App.Platform;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.App.Ratting;
using EveIncomeCockpit.App.Sessions;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Colonies;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Corporation;
using EveIncomeCockpit.Infrastructure.Editions;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Mining;
using EveIncomeCockpit.Infrastructure.Provenance;
using EveIncomeCockpit.Infrastructure.Sessions;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App;

/// <summary>
/// Composition root: creates the long-lived services once at startup.
/// </summary>
public sealed class AppServices : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly HttpClient _downloadClient;
    private readonly SigningKeyCache _signingKeys;
    private OpenDatabase? _openDatabase;

    public AppServices(string databasePath, TimeProvider timeProvider)
    {
        DatabasePath = databasePath;
        Clock = timeProvider;
        Backup = new DatabaseBackup(timeProvider);
        Migrator = new DatabaseMigrator(MigrationCatalog.All, Backup);
        Restore = new BackupRestore(databasePath, Backup);
        RealData = AppEdition.Current.IsTest ? new RealDataCopy(Infrastructure.Storage.DatabasePath.For(AppEdition.Release), databasePath, Backup) : null;
        _httpClient = CreateHttpClient();
        _signingKeys = new SigningKeyCache(_httpClient, timeProvider);

        var options = EveAppRegistration.Options;
        var tokens = new TokenClient(_httpClient, options, timeProvider);
        var validator = new AccessTokenValidator(options, timeProvider);

        Wipe = new DataWipe(databasePath);
        Settings = new AppSettingsStore(databasePath, timeProvider);
        Characters = new CharacterStore(databasePath, timeProvider);
        SignOut = new CharacterSignOut(Characters, tokens);
        Modules = new CharacterModuleStore(databasePath, timeProvider);
        Login = CreateLogin(options, tokens, validator);
        Esi = CreateEsiClient(databasePath, timeProvider, new AccessTokenProvider(
            tokens, _signingKeys.GetAsync, validator, Characters, timeProvider));
        Wallet = new WalletStore(databasePath, DataVersion);
        Wealth = new AssetModuleStores(Wallet, new AssetStore(databasePath), new MarketOrderStore(databasePath),
            new PriceStore(databasePath), new ItemTypeStore(databasePath), new LocationNameStore(databasePath),
            new WealthStore(databasePath));
        Assignments = new AssignmentStore(databasePath, timeProvider);
        ContractStore = new ContractStore(databasePath);
        OrderArchive = new MarketOrderArchive(databasePath);
        var orderReadings = new OrderReadingStore(databasePath);
        FeeBasis = new FeeBasisStore(databasePath, timeProvider);
        DropDecisions = new DropDecisionStore(databasePath, timeProvider);
        Traders = new TradingCharacterStore(Settings);
        Industry = IndustryStores.Open(databasePath, timeProvider);
        Mining = new MiningLedgerStore(databasePath);
        Loyalty = LoyaltyStores.Open(databasePath);
        var dataFolder = Path.GetDirectoryName(Path.GetFullPath(databasePath))!;
        var schematics = new PlanetSchematicLibrary(dataFolder);
        Colonies = new ColonyStore(databasePath, schematics);
        Corporation = new CorporationStore(databasePath);
        Buyback = BuybackStores.Open(databasePath, timeProvider);
        JaniceKeys = new JaniceKeyStore(Settings);
        Recipes = new RecipeLibrary(dataFolder);
        _downloadClient = CreateDownloadClient();
        var itemGroups = new ItemGroupLibrary(dataFolder);
        var universe = new StaticUniverse(dataFolder);
        var blueprintPrices = new BlueprintNpcPrices(dataFolder);
        RecipeUpdater = new RecipeUpdater(_downloadClient, Recipes, [itemGroups, schematics, blueprintPrices, .. universe.Files]);
        Contracts = new ContractBook(ContractStore, Wallet, Wealth.Types, Wealth.Prices, new ContractPurposeStore(databasePath, timeProvider), DataVersion);
        var janice = new JaniceClient(_httpClient, JaniceKeys, Buyback.Appraisals, timeProvider);
        SyncSources = SyncSourceCatalog.Create(Wealth, ContractStore, OrderArchive, orderReadings, FeeBasis, Industry, Mining, Colonies, Corporation, Buyback, Loyalty, janice, timeProvider, universe);
        SyncRuns = new SyncRunStore(databasePath, timeProvider);
        SyncHistory = new SyncHistory(databasePath);
        SyncReadiness = new SyncReadiness(new EsiCacheStore(databasePath), new EsiRateBlockStore(databasePath), timeProvider);
        Sync = CreateSyncRunner(timeProvider);
        Provenance = new ProvenanceBook(new ProvenanceSources(new ProvenanceSourceStore(databasePath), Contracts, Wallet, OrderArchive, orderReadings,
            Wealth, new OpeningValuationStore(databasePath), DropDecisions, FeeBasis, Traders, timeProvider)
        {
            Industry = new IndustryInputs(Industry, () => Recipes.Current, Wallet, Wealth.Locations),
            Mining = Mining,
            Consumed = new ConsumedGoodsStore(databasePath),
            ConsumptionGate = new ConsumptionGate(SyncRuns, SyncHistory),
            Loyalty = Loyalty,
        }, DataVersion);
        Trading = new TradingBook(Provenance, Contracts, Wallet, Assignments, DataVersion, Traders);
        IncomeReport = new IncomeReport(Wallet, Characters, Assignments, SyncRuns, Contracts, Trading, Wealth.Types, timeProvider);
        WealthReport = new WealthReport(Wealth, Characters, Contracts, timeProvider);
        ContractReport = new ContractReport(Contracts, Provenance, Characters, Wealth, Buyback.Appraisals, timeProvider);
        ProvenanceReport = new ProvenanceReport(Provenance, Characters, Wealth, DropDecisions, Traders);
        TradingReport = new TradingReport(Trading, Characters, Wealth, Wallet, IncomeReport, Traders, timeProvider);
        RattingReport = new RattingReport(Wallet, Characters, Contracts, Trading, Provenance, Wealth, Assignments, timeProvider);
        IndustryReport = new IndustryReport(Wallet, Characters, Contracts, Trading, Industry, Wealth, timeProvider, blueprintPrices);
        MiningReport = new MiningReport(Mining, Characters, Wealth, IncomeReport, timeProvider, universe, () => SyncHistory.EverSucceeded(MiningLedgerSource.SourceId));
        IncursionReport = new IncursionReport(Wallet, Characters, Loyalty.Balances, () => StorePurchases(), timeProvider);
        LoyaltyStoreReport = new LoyaltyStoreReport(Trading, Contracts, Characters, Wallet, Loyalty.Balances, Buyback.Names, Wealth.Types, timeProvider);
        ColonyReport = new ColonyReport(Colonies, Characters, Wealth, schematics, IncomeReport, timeProvider);
        OverviewReport = new OverviewReport(IncomeReport, WealthReport, Colonies, Characters, timeProvider);
        CorporationReport = new CorporationReport(Corporation, Characters, timeProvider);
        BuybackReport = new BuybackReport(Buyback, ContractStore, Characters, Corporation, Wealth, itemGroups, janice, timeProvider);
        SessionReport = new SessionReport(new SessionStore(databasePath), Wallet, Characters, timeProvider);
    }

    public string DatabasePath { get; }

    /// <summary>Changes with every commit while the database is held open; caches of whole-account books follow it.</summary>
    public DataVersion DataVersion { get; } = new();

    public TimeProvider Clock { get; }

    public DatabaseMigrator Migrator { get; }

    public DatabaseBackup Backup { get; }

    public BackupRestore Restore { get; }

    /// <summary>Only the test app copies data, from the installed app.</summary>
    public RealDataCopy? RealData { get; }

    /// <summary>What happened to a copy made at this start, for the settings to mention; empty on a normal start.</summary>
    public string RealDataStatus { get; set; } = "";

    public DataWipe Wipe { get; }

    public CharacterSignOut SignOut { get; }

    /// <summary>What happened to a restore scheduled for this start, for the settings to mention; empty on a normal start.</summary>
    public string RestoreStatus { get; set; } = "";

    public AppSettingsStore Settings { get; }

    public CharacterStore Characters { get; }

    public CharacterModuleStore Modules { get; }

    /// <summary>Own characters the user marked as traders; their purchases form one pool.</summary>
    public TradingCharacterStore Traders { get; }

    public CharacterLogin Login { get; }

    public EsiClient Esi { get; }

    public SyncRunStore SyncRuns { get; }

    public SyncHistory SyncHistory { get; }

    public SyncReadiness SyncReadiness { get; }

    public SyncRunner Sync { get; }

    public WalletStore Wallet { get; }

    public AssetModuleStores Wealth { get; }

    public AssignmentStore Assignments { get; }

    public ContractStore ContractStore { get; }

    public MarketOrderArchive OrderArchive { get; }

    public FeeBasisStore FeeBasis { get; }

    public DropDecisionStore DropDecisions { get; }

    public IndustryStores Industry { get; }

    public MiningLedgerStore Mining { get; }

    public LoyaltyStores Loyalty { get; }

    public LoyaltyStoreReport LoyaltyStoreReport { get; }

    public ColonyStore Colonies { get; }

    public CorporationStore Corporation { get; }

    public BuybackStores Buyback { get; }

    public JaniceKeyStore JaniceKeys { get; }

    /// <summary>The industry recipes in use: shipped, or the newer release installed before a sync.</summary>
    public RecipeLibrary Recipes { get; }

    public RecipeUpdater RecipeUpdater { get; }

    public ContractBook Contracts { get; }

    public IncomeReport IncomeReport { get; }

    public WealthReport WealthReport { get; }

    public ContractReport ContractReport { get; }

    public ProvenanceBook Provenance { get; }

    public TradingBook Trading { get; }

    public TradingReport TradingReport { get; }

    public RattingReport RattingReport { get; }

    public IndustryReport IndustryReport { get; }

    public MiningReport MiningReport { get; }

    public IncursionReport IncursionReport { get; }

    public ColonyReport ColonyReport { get; }

    public OverviewReport OverviewReport { get; }

    public CorporationReport CorporationReport { get; }

    public BuybackReport BuybackReport { get; }

    public SessionReport SessionReport { get; }

    public ProvenanceReport ProvenanceReport { get; }

    public IReadOnlyList<ISyncSource> SyncSources { get; }

    /// <summary>Called once the database is migrated; from then on writes are checkpointed in batches.</summary>
    public void KeepDatabaseOpen()
    {
        _openDatabase ??= new OpenDatabase(DatabasePath, DataVersion);
    }

    public void Dispose()
    {
        _openDatabase?.Dispose();
        _signingKeys.Dispose();
        _httpClient.Dispose();
        _downloadClient.Dispose();
    }

    // Store purchases come from the whole provenance build, which is cached until the database changes.
    private List<Core.Loyalty.StorePurchase> StorePurchases()
    {
        var own = Characters.List().Select(character => long.Parse(character.CharacterId, System.Globalization.CultureInfo.InvariantCulture)).ToHashSet();

        return Provenance.Load(own).Store.Purchases.Select(result => result.Purchase).ToList();
    }

    private CharacterLogin CreateLogin(SsoOptions options, TokenClient tokens, AccessTokenValidator validator)
    {
        return new CharacterLogin(new CharacterLoginServices(
            options,
            new LoopbackCallback(options, () => LoginDonePage.Html(ThemeApplier.Current)),
            LinkOpener.OpenPage,
            tokens,
            _signingKeys.GetAsync,
            validator,
            Characters,
            Modules));
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        EsiUserAgent.Apply(client.DefaultRequestHeaders, AppVersion());

        return client;
    }

    // Changed static data tables can reach about 30 MB, far beyond the API client's short timeout.
    private static HttpClient CreateDownloadClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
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
            new SyncStepExecutor(SyncRuns, timeProvider, ErrorReporting.Log.Write),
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
}
