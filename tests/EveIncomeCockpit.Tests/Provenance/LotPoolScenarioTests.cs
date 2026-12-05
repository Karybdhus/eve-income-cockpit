using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Storage;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;

namespace EveIncomeCockpit.Tests.Provenance;

/// <summary>
/// Purchases of three characters on 1 Dec: traders 1 and 3 share one pool, miner 2 keeps its own. Trader 1 buys 10
/// Tritanium at 5. On 2 Dec trader 3 sells 4 and miner 2 sells 3 of its own ore. On 3 Dec trader 1 hands 5 to the miner
/// by contract, who sells 5 on 4 Dec: these keep their purchase cost. No character has opening stock.
/// </summary>
public sealed class LotPoolScenarioTests : IDisposable
{
    private const int Tritanium = 34;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly HashSet<long> Own = [1, 2, 3];

    private readonly TemporaryDatabase _database = new();
    private readonly ProvenanceBook _provenance;

    public LotPoolScenarioTests()
    {
        var clock = new FixedClock(Day.AddDays(5));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Wallet.SaveTransactions(
        [
            Transaction(1, owner: 1, Day, 10, isBuy: true),
            Transaction(2, owner: 3, Day.AddDays(1), 4, isBuy: false),
            Transaction(3, owner: 2, Day.AddDays(1), 3, isBuy: false),
            Transaction(4, owner: 2, Day.AddDays(3), 5, isBuy: false),
        ]);
        var contractStore = new ContractStore(_database.FilePath);
        var exchange = ItemExchange(id: 30, issuer: 1, assignee: 2, acceptor: 2, price: 0m, status: ContractStatus.Finished);
        var handover = exchange with { DateIssued = Day.AddDays(2), DateCompleted = Day.AddDays(2) };
        contractStore.SaveObserved("1", Day.AddDays(5), [handover]);
        contractStore.SaveItems(30, Day.AddDays(5), [Offered(Tritanium, 5)]);

        var traders = new TradingCharacterStore(new AppSettingsStore(_database.FilePath, clock));
        traders.Set(1, isTrader: true);
        traders.Set(3, isTrader: true);
        _provenance = ProvenanceFixture.Book(_database.FilePath, new ContractBook(contractStore, stores.Wallet, stores.Types, stores.Prices), stores, clock);
    }

    [Fact]
    public void Traders_share_their_purchases_and_a_handover_carries_the_cost_to_the_miner()
    {
        var covers = _provenance.Load(Own).CoverBySale;

        Assert.Equal(4, covers["tx:2"].PurchasedQuantity);
        Assert.Equal(3, covers["tx:3"].Uncovered);
        Assert.Equal(5, covers["tx:4"].PurchasedQuantity);
        Assert.Equal(5 * 5m, covers["tx:4"].ProfitCost);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static WalletTransaction Transaction(long id, long owner, DateTimeOffset at, int quantity, bool isBuy)
    {
        return new WalletTransaction(id, owner, at, Tritanium, quantity, isBuy ? 5m : 7m, Stranger, 60003760, isBuy, IsPersonal: true, id * 10);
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
