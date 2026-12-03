using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class WealthSnapshotTests : IDisposable
{
    private const string Character = "90000001";

    private readonly EsiFixture _esi = new();
    private readonly AssetModuleStores _stores;
    private readonly SyncSourceContext _context;

    public WealthSnapshotTests()
    {
        _stores = AssetModuleFixture.Stores(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    [Fact]
    public async Task Wallet_and_asset_sync_creates_one_measurement_without_creating_income()
    {
        var now = _esi.Clock.GetUtcNow();
        _stores.Assets.SaveScan(Character, now, [AssetSamples.InStation(1, 34, 10)]);
        _stores.Orders.Replace(Character, now, [new MarketOrder(1, 34, EveIds.StationJita44, false, 6m, 2, 2, null, now)]);
        _stores.Prices.SaveQuote(new JitaQuote(34, 5m, 5m, now));
        _esi.Server.Reply(() => EsiFixture.Json("1000.01"));

        var result = await Source().RunAsync(_context, TestContext.Current.CancellationToken);

        var snapshot = Assert.Single(_stores.Wealth.LatestPerCharacter(now));
        Assert.True(result.IsComplete);
        Assert.Equal(1050.01m, snapshot.Secured);
        Assert.Equal(12m, snapshot.SellPending);
        Assert.Equal(50m, snapshot.Assets!.ByCategory[WealthCategory.Other]);
        Assert.Empty(_stores.Wallet.Journal(now.AddDays(-1), now.AddDays(1)));
    }

    [Fact]
    public async Task Stale_assets_and_never_read_orders_are_unknown_not_old_or_zero()
    {
        _stores.Assets.SaveScan(Character, _esi.Clock.GetUtcNow(), [AssetSamples.InStation(1, 34, 10)]);
        _esi.Clock.Advance(TimeSpan.FromHours(3));
        _esi.Server.Reply(() => EsiFixture.Json("5"));

        var result = await Source().RunAsync(_context, TestContext.Current.CancellationToken);

        var snapshot = Assert.Single(_stores.Wealth.LatestPerCharacter(_esi.Clock.GetUtcNow()));
        Assert.False(result.IsComplete);
        Assert.Null(snapshot.Secured);
        Assert.Equal([WealthPart.Assets, WealthPart.BuyOrders, WealthPart.SellOrders], snapshot.MissingParts);
    }

    [Fact]
    public void Hourly_snapshots_replace_only_the_same_character_hour()
    {
        var hour = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        _stores.Wealth.Save(new WealthSnapshot(Character, hour.AddMinutes(5), 1m, null, 0m, 0m));
        _stores.Wealth.Save(new WealthSnapshot(Character, hour.AddMinutes(50), 2m, null, 0m, 0m));
        _stores.Wealth.Save(new WealthSnapshot(Character, hour.AddMinutes(65), 3m, null, 0m, 0m));
        _stores.Wealth.Save(new WealthSnapshot("2", hour.AddMinutes(10), 4m, null, 0m, 0m));

        var history = _stores.Wealth.Between(hour, hour.AddHours(2));

        Assert.Equal([2m, 3m, 4m], history.Select(snapshot => snapshot.Wallet!.Value).Order());
        Assert.Equal(3m, _stores.Wealth.LatestPerCharacter(hour.AddHours(2)).Single(snapshot => snapshot.CharacterId == Character).Wallet);
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private WealthSnapshotSource Source()
    {
        return new WealthSnapshotSource(_stores, _esi.Clock);
    }
}
