using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Provenance;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Provenance;

/// <summary>
/// Character 1 buys 10 Tritanium at 5 on 1 Dec and hands them to trader 2 in a direct trade on 2 Dec, who sells them
/// on 3 Dec. On 4 Dec the trader pays 1,000 ISK to a stranger in a direct trade and two unpriced modules show up; on
/// 6 Dec three more units arrive without any ISK. Scans run before and after each step.
/// </summary>
public sealed class DirectTradeScenarioTests : IDisposable
{
    private const int Tritanium = 34;
    private const int FirstModule = 6001;
    private const int SecondModule = 6002;
    private const int Gift = 6003;
    private const long Stranger = 999;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly HashSet<long> Own = [1, 2];

    private readonly TemporaryDatabase _database = new();
    private readonly FixedClock _clock = new(Day.AddDays(8));
    private readonly AssetModuleStores _stores;
    private readonly ContractBook _contracts;

    public DirectTradeScenarioTests()
    {
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(_clock)).Migrate(_database.FilePath);
        _stores = AssetModuleFixture.Stores(_database.FilePath);
        _stores.Types.Save(AssetSamples.Type(FirstModule, EveIds.CategoryModule));
        _stores.Types.Save(AssetSamples.Type(SecondModule, EveIds.CategoryModule));
        _stores.Types.Save(AssetSamples.Type(Gift, EveIds.CategoryModule));

        SaveScans();
        _stores.Wallet.SaveTransactions(
        [
            new WalletTransaction(1, 1, Day.AddHours(1), Tritanium, 10, 5m, Stranger, EveIds.StationJita44, IsBuy: true, IsPersonal: true, 10),
            new WalletTransaction(2, 2, Day.AddDays(2), Tritanium, 10, 7m, Stranger, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 20),
        ]);
        _stores.Wallet.SaveJournal(
        [
            DirectTrade(1, owner: 1, Day.AddDays(1), first: 1, second: 2, amount: 0m),
            DirectTrade(2, owner: 2, Day.AddDays(1), first: 1, second: 2, amount: 0m),
            DirectTrade(3, owner: 2, Day.AddDays(3), first: 2, second: Stranger, amount: -1000m),
        ]);

        new TradingCharacterStore(new AppSettingsStore(_database.FilePath, _clock)).Set(2, isTrader: true);
        _contracts = new ContractBook(new ContractStore(_database.FilePath), _stores.Wallet, _stores.Types, _stores.Prices);
    }

    [Fact]
    public void Goods_handed_over_in_a_direct_trade_keep_their_purchase_cost()
    {
        var cover = Load().CoverBySale["tx:2"];

        Assert.Equal(10, cover.PurchasedQuantity);
        Assert.Equal(10 * 5m, cover.ProfitCost);
    }

    [Fact]
    public void Isk_paid_to_a_stranger_buys_what_showed_up_right_after_split_by_quantity_without_prices()
    {
        var lots = Load().Lots.Where(lot => lot.TypeId is FirstModule or SecondModule).ToList();

        Assert.Equal(2, lots.Count);
        Assert.All(lots, lot => Assert.Equal(LotOrigin.ContractPurchase, lot.Origin));
        Assert.All(lots, lot => Assert.Equal(500m, lot.UnitCost));
        Assert.All(lots, lot => Assert.NotEqual(LotPools.Shared, lot.Pool));
    }

    [Fact]
    public void Goods_arriving_without_isk_are_a_gift_until_the_user_says_otherwise()
    {
        var decisions = new DropDecisionStore(_database.FilePath, _clock);

        var gift = Assert.Single(Load().Lots, lot => lot.TypeId == Gift);
        Assert.Equal((LotOrigin.Drop, 0m, 3L), (gift.Origin, gift.UnitCost, gift.Quantity));

        var candidate = new DropCandidate(Gift, gift.Quantity, gift.At);
        decisions.SetPrice(candidate, 300m);
        var bought = Assert.Single(Load().Lots, lot => lot.TypeId == Gift);
        Assert.Equal((LotOrigin.ContractPurchase, 100m), (bought.Origin, bought.UnitCost));

        decisions.Decide(candidate, confirmed: false);
        Assert.DoesNotContain(Load().Lots, lot => lot.TypeId == Gift);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private ProvenanceLedger Load()
    {
        return ProvenanceFixture.Book(_database.FilePath, _contracts, _stores, _clock).Load(Own);
    }

    private void SaveScans()
    {
        var tritanium = AssetSamples.InStation(100, Tritanium, 10);
        var modules = new[] { AssetSamples.InStation(201, FirstModule, 1), AssetSamples.InStation(202, SecondModule, 1) };
        var gift = AssetSamples.InStation(203, Gift, 3);

        _stores.Assets.SaveScan("1", Day, []);
        _stores.Assets.SaveScan("2", Day, []);
        _stores.Assets.SaveScan("1", Day.AddHours(2), [tritanium]);
        _stores.Assets.SaveScan("1", Day.AddDays(1).AddHours(-1), [tritanium]);
        _stores.Assets.SaveScan("2", Day.AddDays(1).AddHours(-1), []);
        _stores.Assets.SaveScan("1", Day.AddDays(1).AddHours(1), []);
        _stores.Assets.SaveScan("2", Day.AddDays(1).AddHours(1), [AssetSamples.InStation(200, Tritanium, 10)]);
        _stores.Assets.SaveScan("2", Day.AddDays(2).AddHours(1), []);
        _stores.Assets.SaveScan("2", Day.AddDays(3).AddHours(1), modules);
        _stores.Assets.SaveScan("2", Day.AddDays(4), modules);
        _stores.Assets.SaveScan("2", Day.AddDays(5).AddHours(1), [.. modules, gift]);
        _stores.Assets.SaveScan("2", Day.AddDays(6), [.. modules, gift]);
        _stores.Assets.SaveScan("2", Day.AddDays(7), [.. modules, gift]);
    }

    private static JournalEntry DirectTrade(long id, long owner, DateTimeOffset at, long first, long second, decimal amount)
    {
        return new JournalEntry(id, owner, at, "player_trading", amount, null, first, second, null, null, "Direct trade", null, null, null);
    }
}
