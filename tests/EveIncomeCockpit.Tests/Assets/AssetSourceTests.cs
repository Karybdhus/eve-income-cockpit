using System.Globalization;
using System.Net;
using System.Net.Http.Headers;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class AssetSourceTests : IDisposable
{
    private const string Character = "90000001";

    private readonly EsiFixture _esi = new();
    private readonly AssetModuleStores _stores;
    private readonly SyncSourceContext _context;

    public AssetSourceTests()
    {
        _stores = AssetModuleFixture.Stores(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    [Fact]
    public async Task Asset_pages_of_one_snapshot_are_stored_as_one_scan()
    {
        Reply(pages: 2, """[{"item_id":1,"type_id":587,"location_id":60003760,"location_type":"station","location_flag":"Hangar","quantity":1,"is_singleton":true}]""");
        Reply(pages: 2, """[{"item_id":2,"type_id":2048,"location_id":1,"location_type":"item","location_flag":"HiSlot0","quantity":1,"is_singleton":true}]""");

        await new AssetSource(_stores.Assets, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Equal([1L, 2L], _stores.Assets.CurrentItems(Character).Select(item => item.ItemId).Order());
        Assert.True(_stores.Assets.LatestScan(Character)!.IsOpening);
    }

    // ESI built this list 40 minutes ago (20 minutes of its hour are left); a sale since then is not in it yet.
    [Fact]
    public async Task A_scan_is_dated_when_esi_built_its_cache_not_when_it_was_read()
    {
        Reply(pages: 1, """[{"item_id":1,"type_id":587,"location_id":60003760,"location_type":"station","location_flag":"Hangar","quantity":1,"is_singleton":true}]""", TimeSpan.FromMinutes(20));

        await new AssetSource(_stores.Assets, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Equal(_esi.Clock.GetUtcNow().AddMinutes(-40), _stores.Assets.LatestScan(Character)!.ObservedAt);
    }

    [Fact]
    public async Task A_duplicate_item_across_pages_rejects_the_scan()
    {
        const string row = """[{"item_id":1,"type_id":34,"location_id":60003760,"location_type":"station","location_flag":"Hangar","quantity":5,"is_singleton":false}]""";
        Reply(pages: 2, row);
        Reply(pages: 2, row);

        await Assert.ThrowsAsync<SyncImportException>(
            () => new AssetSource(_stores.Assets, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken));

        Assert.Null(_stores.Assets.LatestScan(Character));
    }

    [Fact]
    public async Task Orders_are_replaced_and_an_empty_list_is_a_measured_empty_state()
    {
        Reply(pages: 1, """[{"order_id":5,"type_id":34,"location_id":60003760,"is_buy_order":true,"price":5.5,"volume_remain":10,"volume_total":10,"escrow":55,"issued":"2026-12-01T10:00:00Z"}]""");
        Reply(pages: 1, "[]");
        var source = new MarketOrderSource(_stores.Orders, _esi.Clock);

        await source.RunAsync(_context, TestContext.Current.CancellationToken);
        Assert.Single(_stores.Orders.Current(Character)!.Value.Orders);

        _esi.Clock.Advance(TimeSpan.FromHours(1));
        await source.RunAsync(_context, TestContext.Current.CancellationToken);
        Assert.Empty(_stores.Orders.Current(Character)!.Value.Orders);
    }

    [Fact]
    public async Task Unknown_item_types_are_read_once_in_english_and_german_with_their_category()
    {
        _stores.Assets.SaveScan(Character, AssetSamples.At, [AssetSamples.InStation(1, 587, 1)]);
        Reply(pages: 1, """{"type_id":587,"group_id":25,"name":"Rifter","dogma_attributes":[{"attribute_id":1692,"value":1}]}""");
        Reply(pages: 1, """{"type_id":587,"group_id":25,"name":"Rifter DE"}""");
        Reply(pages: 1, """{"group_id":25,"category_id":6,"name":"Frigate"}""");
        var source = new ItemTypeSource(_stores.Types, _stores.Assets, _stores.Orders);

        await source.RunAsync(_context, TestContext.Current.CancellationToken);
        await source.RunAsync(_context, TestContext.Current.CancellationToken);

        var type = _stores.Types.All()[587];
        Assert.Equal(("Rifter", "Rifter DE", 6, 1), (type.NameEnglish, type.NameGerman, type.CategoryId, type.MetaGroupId));
        Assert.Equal(3, _esi.Server.Requests.Count);
        Assert.Null(_esi.Server.Requests[0].Headers.Authorization);
    }

    // The shipped static data names the type, so ESI is not asked at all.
    [Fact]
    public async Task Item_types_of_the_static_data_need_no_request()
    {
        _stores.Assets.SaveScan(Character, AssetSamples.At, [AssetSamples.InStation(1, 587, 1)]);
        var universe = new StaticUniverse(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

        await new ItemTypeSource(_stores.Types, _stores.Assets, _stores.Orders, universe).RunAsync(_context, TestContext.Current.CancellationToken);

        var type = _stores.Types.All()[587];
        Assert.Equal(("Rifter", 25, 6), (type.NameEnglish, type.GroupId, type.CategoryId));
        Assert.Empty(_esi.Server.Requests);
    }

    [Fact]
    public async Task Huge_dogma_values_like_the_mass_of_compressed_ore_are_accepted()
    {
        _stores.Assets.SaveScan(Character, AssetSamples.At, [AssetSamples.InStation(1, 62532, 1)]);
        Reply(pages: 1, """{"type_id":62532,"group_id":462,"name":"Compressed Omber","dogma_attributes":[{"attribute_id":4,"value":1e35}]}""");
        Reply(pages: 1, """{"type_id":62532,"group_id":462,"name":"Komprimiertes Omber"}""");
        Reply(pages: 1, """{"group_id":462,"category_id":25,"name":"Omber"}""");

        var result = await new ItemTypeSource(_stores.Types, _stores.Assets, _stores.Orders)
            .RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.True(result.IsComplete);
        Assert.Equal("Compressed Omber", _stores.Types.All()[62532].NameEnglish);
    }

    [Fact]
    public async Task A_type_esi_does_not_know_is_skipped_and_reported()
    {
        _stores.Assets.SaveScan(Character, AssetSamples.At, [AssetSamples.InStation(1, 999999, 1)]);
        _esi.Server.Reply(() => EsiFixture.Json("""{"error":"Type not found"}""", HttpStatusCode.NotFound));

        var result = await new ItemTypeSource(_stores.Types, _stores.Assets, _stores.Orders)
            .RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.False(result.IsComplete);
        Assert.Empty(_stores.Types.All());
    }

    [Fact]
    public async Task Jita_prices_are_read_per_type_without_token_and_copies_are_not_priced()
    {
        _stores.Assets.SaveScan(Character, AssetSamples.At, [AssetSamples.InStation(1, 34, 10), AssetSamples.InStation(2, 1000, 1, copy: true)]);
        Reply(pages: 1, """[{"order_id":1,"type_id":34,"location_id":60003760,"is_buy_order":true,"price":5.00},{"order_id":2,"type_id":34,"location_id":60003760,"is_buy_order":false,"price":5.01}]""");
        Reply(pages: 1, """[{"type_id":34,"average_price":4.9,"adjusted_price":3.0},{"type_id":35,"adjusted_price":3.0}]""");

        await new JitaPriceSource(_stores.Prices, _stores.Assets, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        var request = _esi.Server.Requests[0];
        Assert.Equal("/markets/10000002/orders", request.RequestUri!.AbsolutePath[(request.RequestUri.AbsolutePath.IndexOf("/markets", StringComparison.Ordinal))..]);
        Assert.Contains("type_id=34", request.RequestUri.Query, StringComparison.Ordinal);
        Assert.Null(request.Headers.Authorization);
        Assert.Equal(5.005m, _stores.Prices.Book().Find(34)!.Price);
        Assert.Equal(2, _esi.Server.Requests.Count);
        Assert.Equal([34], _stores.Prices.Averages().Keys);
    }

    [Fact]
    public async Task Other_modules_price_the_types_they_value_such_as_mined_ore()
    {
        Reply(pages: 1, """[{"order_id":1,"type_id":81975,"location_id":60003760,"is_buy_order":true,"price":300.00},{"order_id":2,"type_id":81975,"location_id":60003760,"is_buy_order":false,"price":302.00}]""");
        Reply(pages: 1, """[{"type_id":34,"average_price":4.9,"adjusted_price":3.0}]""");
        var source = new JitaPriceSource(_stores.Prices, "mining-prices", DataModule.Mining, _ => [81975, 81975], _esi.Clock);

        await source.RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Contains("type_id=81975", _esi.Server.Requests[0].RequestUri!.Query, StringComparison.Ordinal);
        Assert.Equal(301m, _stores.Prices.Book().Find(81975)!.Price);
        Assert.Equal(2, _esi.Server.Requests.Count);
    }

    [Fact]
    public async Task A_timed_out_order_book_keeps_its_last_price_while_the_other_types_are_read()
    {
        _esi.Server.Reply(() => throw new TaskCanceledException());
        Reply(pages: 1, """[{"order_id":2,"type_id":35,"location_id":60003760,"is_buy_order":false,"price":8.00}]""");
        Reply(pages: 1, """[{"type_id":35,"average_price":7.9,"adjusted_price":3.0}]""");
        var source = new JitaPriceSource(_stores.Prices, "mining-prices", DataModule.Mining, _ => [34, 35], _esi.Clock);

        var result = await source.RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.False(result.IsComplete);
        Assert.Null(_stores.Prices.Book().Find(34));
        Assert.Equal(8m, _stores.Prices.Book().Find(35)!.Price);
    }

    [Fact]
    public async Task Repeated_timeouts_fail_the_step_with_a_retry_time()
    {
        for (var attempt = 0; attempt <= JitaPriceSource.MaxTimeouts; attempt++)
        {
            _esi.Server.Reply(() => throw new TaskCanceledException());
        }

        var source = new JitaPriceSource(_stores.Prices, "mining-prices", DataModule.Mining, _ => [34, 35, 36, 37, 38], _esi.Clock);

        var error = await Assert.ThrowsAsync<EsiException>(() => source.RunAsync(_context, TestContext.Current.CancellationToken));

        Assert.Equal(EsiErrorKind.Timeout, error.Kind);
        Assert.Equal(_esi.Clock.GetUtcNow().AddMinutes(1), error.RetryAt);
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private void Reply(int pages, string body, TimeSpan? cacheLeft = null)
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json(body);
            response.Headers.Add("X-Pages", pages.ToString(CultureInfo.InvariantCulture));
            response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = cacheLeft ?? TimeSpan.FromMinutes(5) };

            return response;
        });
    }
}
