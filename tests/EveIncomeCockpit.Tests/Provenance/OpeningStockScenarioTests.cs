using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Mining;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Mining;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Storage;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;

namespace EveIncomeCockpit.Tests.Provenance;

/// <summary>
/// Opening stock of one character on a hand-calculated data set. The first scan on 1 Dec shows 100 Tritanium and
/// one laser. Before it, Alpha bought 40 Tritanium by contract on 29 Nov (200 ISK) and sold 30 to the corporation
/// on 30 Nov. A sell order for 50 Tritanium was listed on 30 Nov and repriced on 2 Dec, so ESI shows it as issued on
/// 2 Dec. Opening Tritanium: 100 scanned + 50 listed - 40 bought + 30 sold = 140. Later Alpha bought a second laser by
/// contract (4000) on 2 Dec and resold it by contract (5000) on 3 Dec.
/// </summary>
public sealed class OpeningStockScenarioTests : IDisposable
{
    private const long Alpha = 1;
    private const int Tritanium = 34;
    private const int LaserType = 3001;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly HashSet<long> Own = [Alpha];

    private readonly TemporaryDatabase _database = new();
    private readonly ContractBook _contracts;
    private readonly ProvenanceBook _provenance;
    private readonly AssetModuleStores _stores;

    public OpeningStockScenarioTests()
    {
        var clock = new FixedClock(Day.AddDays(5));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        _stores = stores;
        stores.Types.Save(Mineral);
        stores.Types.Save(Laser);
        stores.Assets.SaveScan("1", Day, [AssetSamples.InStation(1, Tritanium, 100), AssetSamples.InStation(2, LaserType, 1)]);
        SaveOrders(stores, new MarketOrderArchive(_database.FilePath));
        stores.Wallet.SaveJournal([Receipt(11, "contract_price_payment_corp", 300m, Day.AddDays(-1)), Receipt(12, "contract_price", 5_000m, Day.AddDays(2))]);
        var contractStore = new ContractStore(_database.FilePath);
        SaveContracts(contractStore);

        _contracts = new ContractBook(contractStore, stores.Wallet, stores.Types, stores.Prices);
        _provenance = ProvenanceFixture.Book(_database.FilePath, _contracts, stores, clock);
    }

    [Fact]
    public void Contract_goods_and_repriced_listings_before_the_first_scan_shape_the_opening_stock()
    {
        var lots = _provenance.Load(Own).Lots;

        Assert.Equal(140, OpeningQuantity(lots, Tritanium));
        Assert.Equal(1, OpeningQuantity(lots, LaserType));
    }

    // Ore mined before the scan is proven own production: it gets a mining lot and leaves the opening stock.
    [Fact]
    public void Ore_mined_before_the_first_scan_is_a_mining_lot_not_opening_stock()
    {
        new MiningLedgerStore(_database.FilePath).SaveObserved("1", Day, [new MiningEntry(Alpha, DateOnly.FromDateTime(Day.UtcDateTime.AddDays(-2)), 30000142, Tritanium, 30)]);

        var lots = _provenance.Load(Own).Lots;

        Assert.Equal(110, OpeningQuantity(lots, Tritanium));
        Assert.Equal(30, lots.Where(lot => lot.Origin == LotOrigin.Mining).Sum(lot => lot.Quantity));
    }

    // Beta bought 10 lasers on the market and handed them to Alpha without a record; Alpha sold them before the scan.
    // Per character Beta would be -10 (clamped to 0) and Alpha +10; the account as a whole had no laser stock beyond the scan.
    [Fact]
    public void Goods_moved_between_own_characters_do_not_become_opening_stock()
    {
        var beta = 2L;
        _stores.Assets.SaveScan("2", Day, []);
        _stores.Wallet.SaveTransactions(
        [
            new WalletTransaction(1, beta, Day.AddDays(-4), LaserType, 10, 100m, Stranger, EveIds.StationJita44, IsBuy: true, IsPersonal: true, 501),
            new WalletTransaction(2, Alpha, Day.AddDays(-3), LaserType, 10, 120m, Stranger, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 502),
        ]);

        var lots = _provenance.Load(new HashSet<long> { Alpha, beta }).Lots;

        Assert.Equal(1, OpeningQuantity(lots, LaserType));
    }

    [Fact]
    public void Units_bought_by_contract_before_the_scan_keep_their_own_lot_and_price()
    {
        var bought = _provenance.Load(Own).Lots.Single(lot => lot.Origin == LotOrigin.ContractPurchase && lot.TypeId == Tritanium);

        Assert.Equal(40, bought.Quantity);
        Assert.Equal(5m, bought.UnitCost);
    }

    // FIFO: the resold laser is the older one from the opening stock; the laser bought on 2 Dec stays in stock.
    [Fact]
    public void A_contract_sale_counts_by_the_origin_of_its_units_not_by_item_type()
    {
        var covers = _provenance.Load(Own).CoverBySale;
        var income = _contracts.Load(Own, covers.GetValueOrDefault).IncomeByContract[12];

        Assert.Equal([new IncomeShare(IncomeCategory.OpeningStockSale, 5_000m)], income.Shares);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static long OpeningQuantity(IEnumerable<Acquisition> lots, int typeId)
    {
        return lots.Where(lot => lot.Origin == LotOrigin.OpeningStock && lot.TypeId == typeId).Sum(lot => lot.Quantity);
    }

    private static void SaveOrders(AssetModuleStores stores, MarketOrderArchive archive)
    {
        var repriced = new MarketOrder(600, Tritanium, EveIds.StationJita44, false, 8m, 50, 50, null, Day.AddDays(1));

        archive.Save("1", [repriced with { Price = 9m, Issued = Day.AddDays(-1) }, repriced]);
        stores.Orders.Replace("1", Day.AddDays(1), [repriced]);
    }

    private static void SaveContracts(ContractStore store)
    {
        var boughtTritanium = Finished(ItemExchange(id: 10, issuer: Stranger, assignee: Alpha, acceptor: Alpha, price: 200m), -3, -2);
        var buyback = Finished(ItemExchange(id: 11, price: 300m), -1, -1);
        var resold = Finished(ItemExchange(id: 12, assignee: Stranger, acceptor: Stranger, price: 5_000m), 2, 2);
        var boughtLaser = Finished(ItemExchange(id: 13, issuer: Stranger, assignee: Alpha, acceptor: Alpha, price: 4_000m), 1, 1);

        store.SaveObserved("1", Day.AddDays(5), [boughtTritanium, buyback, resold, boughtLaser]);
        store.SaveItems(10, Day.AddDays(5), [Offered(Tritanium, 40)]);
        store.SaveItems(11, Day.AddDays(5), [Offered(Tritanium, 30)]);
        store.SaveItems(12, Day.AddDays(5), [Offered(LaserType, 1)]);
        store.SaveItems(13, Day.AddDays(5), [Offered(LaserType, 1)]);
    }

    private static Contract Finished(Contract contract, int issuedDay, int completedDay)
    {
        return contract with { Status = ContractStatus.Finished, DateIssued = Day.AddDays(issuedDay), DateCompleted = Day.AddDays(completedDay) };
    }

    private static JournalEntry Receipt(long contractId, string refType, decimal amount, DateTimeOffset at)
    {
        return new JournalEntry(contractId * 10, Alpha, at, refType, amount, null, null, Alpha, contractId, "contract_id", "synthetic", null, null, null);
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
