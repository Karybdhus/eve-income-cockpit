using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Loyalty;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Loyalty;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Provenance;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Loyalty;

/// <summary>
/// Alpha holds 1 insignia at the first scan (opening stock), buys 1 more for 100,000 on day 1 and has 4 on day 2: two
/// dropped (worth 50,000 each in Jita). On day 3 Alpha buys 2 launchers in the store (10,000,000 ISK, 40,000 LP, 4
/// insignias) and on day 4 sells one for 7,000,000 with 70,000 sales tax. A second store payment of 1,234 ISK on day
/// 5 fits no offer. The LP balance goes 50,000 (day 0), 12,000 (day 3), 11,000 (day 6).
/// </summary>
public sealed class LoyaltyStoreScenarioTests : IDisposable
{
    private const int Launcher = 3001;
    private const int Insignia = 3002;
    private const long Store = 1000100;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly HashSet<long> Own = [1];

    private readonly TemporaryDatabase _database = new();
    private readonly ProvenanceBook _provenance;
    private readonly TradingBook _trading;
    private readonly IncomeReport _income;
    private readonly LoyaltyStoreReport _report;
    private readonly ReportingPeriod _period = ReportingPeriod.LastDays(30, Day.AddDays(7), TimeZoneInfo.Utc);

    public LoyaltyStoreScenarioTests()
    {
        var clock = new FixedClock(Day.AddDays(7));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Types.Save(AssetSamples.Type(Launcher, 7));
        stores.Types.Save(AssetSamples.Type(Insignia, 17));
        stores.Prices.SaveQuote(new JitaQuote(Insignia, 50_000m, 50_000m, Day));
        SaveAssets(stores);
        SaveWallet(stores);
        SaveLoyalty();

        var characters = new CharacterStore(_database.FilePath, clock);
        var contracts = new ContractBook(new ContractStore(_database.FilePath), stores.Wallet, stores.Types, stores.Prices);
        _provenance = ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock);
        _trading = new TradingBook(_provenance, contracts, stores.Wallet);
        _income = new IncomeReport(stores.Wallet, characters, new AssignmentStore(_database.FilePath, clock),
            new SyncRunStore(_database.FilePath, clock), contracts, _trading, stores.Types, clock);
        _report = new LoyaltyStoreReport(_trading, contracts, characters, stores.Wallet, new LoyaltyStore(_database.FilePath),
            new PublicNameStore(_database.FilePath), stores.Types, clock);
    }

    // FIFO uses the opening insignia (0), the bought one (100,000) and the two dropped ones (2 × 50,000).
    [Fact]
    public void The_purchase_costs_its_store_isk_and_its_recipe_with_dropped_items_at_their_value()
    {
        var store = _provenance.Load(Own).Store;

        var result = Assert.Single(store.Purchases);
        Assert.Equal(2, result.Purchase.Count);
        Assert.Equal(40_000, result.Purchase.LpSpent);
        Assert.Equal(200_000m, result.RecipeCost);
        Assert.Equal(100_000m, result.DroppedValue);
        Assert.Equal(10_200_000m, result.Cost);
        Assert.Equal(-1_234m, Assert.Single(store.UnmatchedPayments).Amount);
    }

    // 7,000,000 − 70,000 − 10,200,000 / 2 = 1,830,000; the dropped insignias are loot on the purchase day.
    [Fact]
    public void A_sold_store_item_is_lp_store_income_and_used_up_drops_are_loot()
    {
        var summary = _income.Load(_period).Summary;

        Assert.Equal(1_830_000m, summary.Known[IncomeCategory.LoyaltyStore]);
        Assert.Equal(100_000m, summary.Known[IncomeCategory.Loot]);
        Assert.Equal(0m, summary.Known.GetValueOrDefault(IncomeCategory.TradeProfit));
    }

    [Fact]
    public void The_sale_is_an_lp_store_sale()
    {
        var sale = Assert.Single(_trading.Load(Own).Sales);

        Assert.Equal(SaleKind.LoyaltyStore, sale.Kind);
    }

    // Received: 12,000 − 50,000 + 40,000 = 2,000; the drop to 11,000 has no purchase and stays unassigned.
    [Fact]
    public void The_page_shows_points_spent_received_and_isk_per_point()
    {
        var page = _report.Load(_period);

        Assert.Equal(1_830_000m, page.Profit);
        Assert.Equal(40_000, page.LpSpent);
        Assert.Equal(2_000, page.LpReceived);
        Assert.Equal(1_000, page.UnassignedLp);
        Assert.Equal(1_830_000m / 20_000m, page.IskPerLp);
        Assert.Equal([true, false], page.Purchases.OrderBy(row => row.At).Select(row => row.Matched));
        var sale = Assert.Single(page.Sales);
        Assert.Equal((1L, 20_000L), (sale.StoreUnits, sale.Lp));
        Assert.Equal((7_000_000m, -70_000m, 5_100_000m), (sale.SalePrice, sale.Fees!.Value, sale.Cost!.Value));
    }

    // The page shows the report figures as tiles and fills both tables.
    [Fact]
    public void The_page_tiles_show_profit_points_and_isk_per_point_for_the_chosen_period()
    {
        var page = new LoyaltyStorePageViewModel(_report, new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, TimeProvider.System)));
        page.Period.SelectCommand.Execute(page.Period.Fixed[2]);

        Assert.Equal(
            [UiText.Isk(1_830_000m), UiText.Quantity(40_000) + " LP", UiText.Quantity(2_000) + " LP", UiText.IskPerLp(91.5m)],
            page.Tiles.Select(tile => tile.Value));
        Assert.Equal(UiText.StoreLpReceivedDetail(1_000), page.Tiles[2].Detail);
        Assert.Equal((2, 1), (page.Purchases.Rows.Count, page.Sales.Rows.Count));
        Assert.True(page.HasSales && page.HasPurchases && page.HasLoyalty);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static void SaveAssets(Infrastructure.Assets.AssetModuleStores stores)
    {
        stores.Assets.SaveScan("1", Day, [AssetSamples.InStation(1, Insignia, 1)]);
        stores.Assets.SaveScan("1", Day.AddDays(2), [AssetSamples.InStation(1, Insignia, 4)]);
        stores.Assets.SaveScan("1", Day.AddDays(3).AddMinutes(5), [AssetSamples.InStation(2, Launcher, 2)]);
        stores.Assets.SaveScan("1", Day.AddDays(5), [AssetSamples.InStation(2, Launcher, 1)]);
    }

    private static void SaveWallet(Infrastructure.Assets.AssetModuleStores stores)
    {
        stores.Wallet.SaveTransactions(
        [
            new WalletTransaction(1, 1, Day.AddDays(1), Insignia, 1, 100_000m, 900, EveIds.StationJita44, IsBuy: true, IsPersonal: true, 10),
            new WalletTransaction(2, 1, Day.AddDays(4), Launcher, 1, 7_000_000m, 900, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 20),
        ]);
        stores.Wallet.SaveJournal(
        [
            Entry(10, Day.AddDays(1), "market_transaction", -100_000m, 1),
            Entry(11, Day.AddDays(3), "lp_store", -10_000_000m, null),
            Entry(20, Day.AddDays(4), "market_transaction", 7_000_000m, 2),
            Entry(21, Day.AddDays(4), "transaction_tax", -70_000m, null),
            Entry(30, Day.AddDays(5), "lp_store", -1_234m, null),
        ]);
    }

    private void SaveLoyalty()
    {
        var offer = new LoyaltyOffer(Store, 77, Launcher, 1, 20_000, 5_000_000m, [new OfferItem(Insignia, 2)]);
        new LoyaltyOfferStore(_database.FilePath).SaveIfChanged(Store, Day.AddDays(-1), [offer]);

        var balances = new LoyaltyStore(_database.FilePath);
        balances.Save("1", Day, new Dictionary<long, long> { [Store] = 50_000 });
        balances.Save("1", Day.AddDays(3).AddMinutes(5), new Dictionary<long, long> { [Store] = 12_000 });
        balances.Save("1", Day.AddDays(6), new Dictionary<long, long> { [Store] = 11_000 });
    }

    private static JournalEntry Entry(long id, DateTimeOffset at, string refType, decimal amount, long? contextId)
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
