using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Provenance;

/// <summary>
/// A trader listed one faction module on 30 Nov. The first scan on 1 Dec shows no module in the hangar, because it
/// sits in the sell order; it sells on 2 Dec. Seen in real data: the sale must not lift the account level into a drop.
/// </summary>
public sealed class ListedOpeningStockDropTests : IDisposable
{
    private const int FactionModule = 5001;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();

    [Fact]
    public void Selling_a_unit_listed_at_the_first_scan_is_no_drop()
    {
        var clock = new FixedClock(Day.AddDays(5));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Types.Save(AssetSamples.Type(FactionModule, EveIds.CategoryModule, groupId: 53, metaGroupId: EveIds.MetaGroupFaction));

        for (var day = 0; day < 4; day++)
        {
            stores.Assets.SaveScan("1", Day.AddDays(day), [AssetSamples.InStation(1, 34, 10 + day)]);
        }

        new MarketOrderArchive(_database.FilePath).Save("1", [new MarketOrder(700, FactionModule, EveIds.StationJita44, false, 1000m, 0, 1, null, Day.AddDays(-1))]);
        stores.Wallet.SaveTransactions([new WalletTransaction(1, 1, Day.AddHours(36), FactionModule, 1, 1000m, 900, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 10)]);
        var contracts = new ContractBook(new ContractStore(_database.FilePath), stores.Wallet, stores.Types, stores.Prices);

        var ledger = ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock).Load(new HashSet<long> { 1 });

        Assert.DoesNotContain(ledger.Lots, lot => lot.Origin == LotOrigin.Drop);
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
