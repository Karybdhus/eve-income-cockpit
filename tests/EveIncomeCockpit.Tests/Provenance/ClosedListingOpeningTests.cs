using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Provenance;

/// <summary>
/// A trader listed 2,000 charges on 25 Nov. Seen in real data: the first scan on 1 Dec does not show them, the order
/// is cancelled afterwards and the charges are relisted on 2 Dec in a new order, which is cancelled too; on 4 Dec they
/// are back in the hangar. The charges were owned at the first scan, unless that scan already held them.
/// </summary>
public sealed class ClosedListingOpeningTests : IDisposable
{
    private const int Charge = 20919;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();

    [Fact]
    public void Units_of_an_order_closed_after_the_first_scan_are_opening_stock()
    {
        var ledger = Load(heldAtOpening: 0);

        Assert.Equal(2000, ledger.Lots.Where(lot => lot.TypeId == Charge && lot.Origin == LotOrigin.OpeningStock).Sum(lot => lot.Quantity));
        Assert.DoesNotContain(ledger.Lots, lot => lot.TypeId == Charge && lot.Origin == LotOrigin.Drop);
    }

    [Fact]
    public void Units_back_in_the_first_scan_are_counted_only_once()
    {
        var ledger = Load(heldAtOpening: 2000);

        Assert.Equal(2000, ledger.Lots.Where(lot => lot.TypeId == Charge && lot.Origin == LotOrigin.OpeningStock).Sum(lot => lot.Quantity));
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private EveIncomeCockpit.App.Provenance.ProvenanceLedger Load(long heldAtOpening)
    {
        var clock = new FixedClock(Day.AddDays(5));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Types.Save(AssetSamples.Type(Charge, categoryId: 8));
        AssetItem[] opening = heldAtOpening > 0 ? [AssetSamples.InStation(1, Charge, heldAtOpening)] : [];

        stores.Assets.SaveScan("1", Day, opening);
        stores.Assets.SaveScan("1", Day.AddHours(6), opening);
        stores.Assets.SaveScan("1", Day.AddDays(3), [AssetSamples.InStation(2, Charge, 2000)]);
        stores.Assets.SaveScan("1", Day.AddDays(4), [AssetSamples.InStation(2, Charge, 2000)]);

        var archive = new MarketOrderArchive(_database.FilePath);
        archive.Save("1", [new MarketOrder(700, Charge, EveIds.StationJita44, false, 300m, 2000, 2000, null, Day.AddDays(-6))]);
        archive.Save("1", [new MarketOrder(701, Charge, EveIds.StationJita44, false, 280m, 2000, 2000, null, Day.AddDays(1))]);
        var contracts = new ContractBook(new ContractStore(_database.FilePath), stores.Wallet, stores.Types, stores.Prices);

        return ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock).Load(new HashSet<long> { 1 });
    }
}
