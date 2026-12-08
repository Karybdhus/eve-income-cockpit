using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Colonies;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Colonies;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Colonies;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Provenance;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Colonies;

/// <summary>
/// "Now" is 10 Dec, Bacteria costs 100 at Jita. Alpha has one colony whose extractor ends in 20 hours and whose storage
/// holds 400 Bacteria. On 5 Dec Alpha sold 100 Bacteria at 100 with a sales tax of -100 (9,900) and paid -400 POCO
/// export tax; on 4 Dec -500 colony construction: PI income 9,000. The page drives the period buttons.
/// </summary>
public sealed class ColonyPageScenarioTests : IDisposable
{
    private const int Bacteria = 2393;
    private const int Water = 3645;
    private const int Aqueous = 2268;
    private const int WaterSchematic = 121;
    private const long Planet = 40009077;
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly ColonyPageViewModel _page;
    private readonly AssetModuleStores _stores;

    public ColonyPageScenarioTests()
    {
        var clock = new FixedClock(Now);
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        _stores = stores;
        stores.Types.Save(AssetSamples.Type(Bacteria, EveIds.CategoryPlanetaryCommodities, groupId: 1042));
        stores.Prices.SaveQuote(new JitaQuote(Bacteria, 90m, 110m, Now));
        stores.Locations.Save(Planet, "Jita IV");
        stores.Types.Save(new ItemType(Water, 1042, EveIds.CategoryPlanetaryCommodities, null, "Water", "Wasser"));
        stores.Prices.SaveQuote(new JitaQuote(Water, 400m, 600m, Now));
        stores.Assets.SaveScan("1", Now, [AssetSamples.InStation(1, Water, 300)]);
        var schematics = new PlanetSchematicLibrary(_database.Folder);
        var colonies = new ColonyStore(_database.FilePath, schematics);
        colonies.Replace("1", Now, [new Colony(1, Planet, 30000142, "barren", 4, Now.AddHours(-2),
        [
            new ColonyPin(1, 2848, 2268, null, Now.AddHours(20), []),
            new ColonyPin(2, 2541, null, null, null, [new PinContent(Bacteria, 400), new PinContent(Aqueous, 30_000)]),
            new ColonyPin(3, 2473, null, WaterSchematic, null, []) { LastCycleStart = Now.AddHours(-2).AddMinutes(-10) },
            new ColonyPin(4, 2473, null, WaterSchematic, null, []) { LastCycleStart = Now.AddHours(-3) },
        ])]);

        var sold = new DateTimeOffset(2026, 12, 5, 18, 0, 0, TimeSpan.Zero);
        stores.Wallet.SaveTransactions([new WalletTransaction(1, 1, sold, Bacteria, 100, 100m, 900, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 100)]);
        stores.Wallet.SaveJournal([
            Entry(100, sold, "market_transaction", 10_000m, contextId: 1), Entry(101, sold, "transaction_tax", -100m),
            Entry(102, sold.AddHours(-3), "planetary_export_tax", -400m), Entry(103, sold.AddDays(-1), "planetary_construction", -500m)]);

        var characters = new CharacterStore(_database.FilePath, clock);
        var contracts = new ContractBook(new ContractStore(_database.FilePath), stores.Wallet, stores.Types, stores.Prices);
        var trading = new TradingBook(ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock), contracts, stores.Wallet);
        var income = new IncomeReport(stores.Wallet, characters, new AssignmentStore(_database.FilePath, clock),
            new SyncRunStore(_database.FilePath, clock), contracts, trading, stores.Types, clock);
        _page = new ColonyPageViewModel(new ColonyReport(colonies, characters, stores, schematics, income, clock));
    }

    [Fact]
    public void Thirty_days_show_pi_income_after_poco_tax_and_construction_and_the_colony_state()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        Assert.Equal(UiText.Isk(9_000m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Isk(-900m), _page.Tiles[1].Value);
        Assert.Equal(UiText.Quantity(1), _page.Tiles[2].Value);
        Assert.Equal(UiText.DateTime(Now.AddHours(20)), _page.Tiles[3].Value);
        var section = Assert.Single(_page.Characters);
        Assert.Equal("Alpha", section.Name);
        var colony = Assert.Single(section.Colonies);
        Assert.Equal("Jita IV", colony.Planet);
        Assert.False(colony.IsExpired);
        Assert.Equal(UiText.ShortIsk(9_900m), Assert.Single(_page.Sold).Value);
        Assert.Equal((UiText.Quantity(300), UiText.ShortIsk(150_000m)), (Assert.Single(_page.Stored).At, _page.Stored[0].Value));
    }

    // One of two water factories ran at the update; 30,000 aqueous liquids feed 3,000 per half hour for five hours.
    [Fact]
    public void Running_factories_show_their_recipes_their_stock_and_the_daily_output()
    {
        var colony = Assert.Single(Assert.Single(_page.Characters).Colonies);

        Assert.Equal(UiText.FactoryLines([new FactoryRow(UiText.IsGerman ? "Wasser" : "Water", 2, 1)]), colony.Factories);
        Assert.Contains(UiText.FactoryCounts(1, 2), colony.FactoryState, StringComparison.Ordinal);
        Assert.Contains(UiText.DateTime(Now.AddHours(3)), colony.FactoryState, StringComparison.Ordinal);
        var water = Assert.Single(_page.Production);
        Assert.Equal((UiText.Quantity(960), UiText.ShortIsk(480_000m)), (water.At, water.Value));
    }

    // 100 bacteria bought at 30 before the sale: the purchase is a PI cost, and the sold units stay PI instead of
    // becoming trade profit, so nothing counts twice.
    [Fact]
    public void Bought_planetary_goods_are_a_pi_cost_and_their_sale_stays_pi_income()
    {
        var bought = new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
        _stores.Wallet.SaveTransactions([new WalletTransaction(2, 1, bought, Bacteria, 100, 30m, 800, EveIds.StationJita44, IsBuy: true, IsPersonal: true, 104)]);
        _stores.Wallet.SaveJournal([Entry(104, bought, "market_transaction", -3_000m, contextId: 2)]);

        _page.Refresh();
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        Assert.Equal(UiText.Isk(6_000m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Isk(-3_900m), _page.Tiles[1].Value);
    }

    // The colonies are today's state; only the income follows the period, and without a sale or tax it is unknown.
    [Fact]
    public void A_period_without_pi_activity_keeps_the_colonies_and_shows_unknown_income()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[0]);

        Assert.Equal(UiText.Unknown, _page.Tiles[0].Value);
        Assert.True(_page.HasNoSales);
        Assert.Single(_page.Characters);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static JournalEntry Entry(long id, DateTimeOffset at, string refType, decimal amount, long? contextId = null)
    {
        return new JournalEntry(id, 1, at, refType, amount, null, null, null, contextId, contextId is null ? null : "market_transaction_id",
            "synthetic", null, null, null);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow()
        {
            return now;
        }
    }
}
