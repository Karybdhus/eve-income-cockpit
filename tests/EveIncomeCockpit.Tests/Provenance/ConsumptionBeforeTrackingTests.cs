using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Income;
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
/// Alpha bought 10 Criterion Ciphers at 100 on 1 Dec and ran sites with 8 of them before the first scan on 3 Dec, which
/// shows 2. On 5 Dec the scan shows none: those 2 were used up while tracked. Only they cost ratting income; the 8 used
/// before tracking paid for loot that is opening stock.
/// </summary>
public sealed class ConsumptionBeforeTrackingTests : IDisposable
{
    private const int Cipher = 97265;
    private const int GroupAccelerationGateKeys = 474;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly HashSet<long> Own = [1];

    private readonly TemporaryDatabase _database = new();
    private readonly ProvenanceBook _provenance;
    private readonly IncomeReport _income;

    public ConsumptionBeforeTrackingTests()
    {
        var clock = new FixedClock(Day.AddDays(6));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Types.Save(AssetSamples.Type(Cipher, 17, groupId: GroupAccelerationGateKeys));
        stores.Assets.SaveScan("1", Day.AddDays(2), [AssetSamples.InStation(1, Cipher, 2)]);
        stores.Assets.SaveScan("1", Day.AddDays(4), []);
        stores.Wallet.SaveTransactions(
        [
            new WalletTransaction(1, 1, Day, Cipher, 10, 100m, 900, EveIds.StationJita44, IsBuy: true, IsPersonal: true, 10),
        ]);

        var characters = new CharacterStore(_database.FilePath, clock);
        var contracts = new ContractBook(new ContractStore(_database.FilePath), stores.Wallet, stores.Types, stores.Prices);
        _provenance = ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock);
        _income = new IncomeReport(stores.Wallet, characters, new AssignmentStore(_database.FilePath, clock),
            new SyncRunStore(_database.FilePath, clock), contracts, new TradingBook(_provenance, contracts, stores.Wallet), stores.Types, clock);
    }

    [Fact]
    public void Keys_missing_at_the_first_scan_are_recorded_apart_and_cost_no_period()
    {
        _provenance.Load(Own);
        _provenance.Load(Own);

        var records = new ConsumedGoodsStore(_database.FilePath).All().OrderBy(record => record.At).ToList();
        Assert.Equal([(8L, Day.AddDays(2)), (2L, Day.AddDays(4))], records.Select(record => (record.Quantity, record.At)));
        Assert.False(ConsumedGoodsStore.IsConsumption(records[0].SaleId));

        var summary = _income.Load(ReportingPeriod.LastDays(30, Day.AddDays(6), TimeZoneInfo.Utc)).Summary;

        Assert.Equal(-200m, summary.Known[IncomeCategory.Ratting]);
    }

    public void Dispose()
    {
        _database.Dispose();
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
