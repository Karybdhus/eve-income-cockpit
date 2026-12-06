using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Provenance;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Provenance;

/// <summary>
/// The first scan on 1 Dec shows no cipher. Alpha bought 10 Criterion Ciphers at 100 on 2 Dec and sold 4 on 3 Dec;
/// the scan on 5 Dec shows 2 left. The other 4 were used up in sites: a ratting cost of 400, seen on 5 Dec.
/// </summary>
public sealed class ConsumptionTests : IDisposable
{
    private const int Cipher = 97265;
    private const int GroupAccelerationGateKeys = 474;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly HashSet<long> Own = [1];

    private readonly TemporaryDatabase _database = new();
    private readonly ProvenanceBook _provenance;
    private readonly IncomeReport _income;

    public ConsumptionTests()
    {
        var clock = new FixedClock(Day.AddDays(6));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Types.Save(AssetSamples.Type(Cipher, 17, groupId: GroupAccelerationGateKeys));
        stores.Assets.SaveScan("1", Day, []);
        stores.Assets.SaveScan("1", Day.AddDays(4), [AssetSamples.InStation(1, Cipher, 2)]);
        stores.Wallet.SaveTransactions(
        [
            new WalletTransaction(1, 1, Day.AddDays(1), Cipher, 10, 100m, 900, EveIds.StationJita44, IsBuy: true, IsPersonal: true, 10),
            new WalletTransaction(2, 1, Day.AddDays(2), Cipher, 4, 150m, 900, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 20),
        ]);
        stores.Wallet.SaveJournal([Entry(20, Day.AddDays(2), "market_transaction", 600m, 2), Entry(21, Day.AddDays(2), "transaction_tax", -6m, null)]);

        var characters = new CharacterStore(_database.FilePath, clock);
        var contracts = new ContractBook(new ContractStore(_database.FilePath), stores.Wallet, stores.Types, stores.Prices);
        _provenance = ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock);
        _income = new IncomeReport(stores.Wallet, characters, new AssignmentStore(_database.FilePath, clock),
            new SyncRunStore(_database.FilePath, clock), contracts, new TradingBook(_provenance, contracts, stores.Wallet), stores.Types, clock);
    }

    [Fact]
    public void Bought_keys_missing_from_the_account_are_used_up_once_and_cost_ratting_income()
    {
        _provenance.Load(Own);
        var ledger = _provenance.Load(Own);

        var record = Assert.Single(new ConsumedGoodsStore(_database.FilePath).All());
        Assert.Equal((Cipher, 4L, Day.AddDays(4)), (record.TypeId, record.Quantity, record.At));
        Assert.Equal(2, ledger.Remaining.Where(lot => lot.TypeId == Cipher).Sum(lot => lot.Quantity));

        var summary = _income.Load(ReportingPeriod.LastDays(30, Day.AddDays(6), TimeZoneInfo.Utc)).Summary;

        Assert.Equal(-400m, summary.Known[IncomeCategory.Ratting]);
        Assert.Equal(194m, summary.Known[IncomeCategory.TradeProfit]);
    }

    [Fact]
    public void Only_watched_types_beyond_what_is_held_today_are_used_up_oldest_lots_first()
    {
        Acquisition[] remaining =
        [
            new("old", Cipher, 3, 90m, Day, LotOrigin.MarketPurchase),
            new("new", Cipher, 5, 100m, Day.AddDays(1), LotOrigin.MarketPurchase) { Pool = "trading" },
            new("ore", 1230, 50, 0m, Day, LotOrigin.Mining),
        ];

        var consumed = Consumption.Find(remaining, new Dictionary<int, long> { [Cipher] = 4 }, typeId => typeId == Cipher);

        Assert.Equal([new ConsumedUnits(Cipher, LotPools.Shared, 3), new ConsumedUnits(Cipher, "trading", 1)], consumed);
    }

    public void Dispose()
    {
        _database.Dispose();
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
