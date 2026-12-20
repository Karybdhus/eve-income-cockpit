using System.Globalization;
using System.Net.Http.Headers;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class JitaPriceSourceTests : IDisposable
{
    private const string Character = "90000001";
    private const string Averages = """[{"type_id":34,"average_price":4.9,"adjusted_price":3.0},{"type_id":35,"adjusted_price":3.0}]""";

    private readonly EsiFixture _esi = new();
    private readonly AssetModuleStores _stores;
    private readonly SyncSourceContext _context;

    public JitaPriceSourceTests()
    {
        _stores = AssetModuleFixture.Stores(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    [Fact]
    public async Task Jita_prices_are_read_per_type_without_token_and_copies_are_not_priced()
    {
        _stores.Assets.SaveScan(Character, AssetSamples.At, [AssetSamples.InStation(1, 34, 10), AssetSamples.InStation(2, 1000, 1, copy: true)]);
        Reply("""[{"order_id":1,"type_id":34,"location_id":60003760,"is_buy_order":true,"price":5.00},{"order_id":2,"type_id":34,"location_id":60003760,"is_buy_order":false,"price":5.01}]""");
        Reply(Averages);

        await new JitaPriceSource(_stores.Prices, _stores.Assets, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        var request = _esi.Server.Requests[0];
        Assert.EndsWith("/markets/10000002/orders", request.RequestUri!.AbsolutePath, StringComparison.Ordinal);
        Assert.Contains("type_id=34", request.RequestUri.Query, StringComparison.Ordinal);
        Assert.Null(request.Headers.Authorization);
        Assert.Equal(5.005m, _stores.Prices.Book().Find(34)!.Price);
        Assert.Equal(2, _esi.Server.Requests.Count);
        Assert.Equal([34], _stores.Prices.Averages().Keys);
    }

    [Fact]
    public async Task Other_modules_price_the_types_they_value_such_as_mined_ore()
    {
        Reply("""[{"order_id":1,"type_id":81975,"location_id":60003760,"is_buy_order":true,"price":300.00},{"order_id":2,"type_id":81975,"location_id":60003760,"is_buy_order":false,"price":302.00}]""");
        Reply(Averages);

        await Source(81975, 81975).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Contains("type_id=81975", _esi.Server.Requests[0].RequestUri!.Query, StringComparison.Ordinal);
        Assert.Equal(301m, _stores.Prices.Book().Find(81975)!.Price);
        Assert.Equal(2, _esi.Server.Requests.Count);
    }

    // Many types are read side by side; every one of them still ends up with its own quote.
    [Fact]
    public async Task Many_types_are_read_in_parallel_and_each_keeps_its_own_price()
    {
        var typeIds = Enumerable.Range(100, 3 * JitaPriceSource.ParallelReads).ToArray();

        foreach (var typeId in typeIds)
        {
            ReplyTo(typeId, $$"""[{"order_id":{{typeId}},"type_id":{{typeId}},"location_id":60003760,"is_buy_order":false,"price":{{typeId}}.00}]""");
        }

        Reply(Averages);

        await Source(typeIds).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.All(typeIds, typeId => Assert.Equal(typeId, _stores.Prices.Quotes().Single(quote => quote.TypeId == typeId).BestAsk));
    }

    [Fact]
    public async Task A_quote_younger_than_a_day_is_not_read_again()
    {
        _stores.Prices.SaveQuote(new JitaQuote(34, 5m, 6m, _esi.Clock.GetUtcNow().AddHours(-23)));
        Reply(Averages);

        await Source(34).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Single(_esi.Server.Requests);
        Assert.DoesNotContain("type_id", _esi.Server.Requests[0].RequestUri!.Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_quote_older_than_a_day_is_read_again()
    {
        _stores.Prices.SaveQuote(new JitaQuote(34, 5m, 6m, _esi.Clock.GetUtcNow().AddHours(-25)));
        Reply("""[{"order_id":1,"type_id":34,"location_id":60003760,"is_buy_order":false,"price":7.00}]""");
        Reply(Averages);

        await Source(34).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Equal(7m, _stores.Prices.Quotes().Single().BestAsk);
        Assert.Equal(_esi.Clock.GetUtcNow(), _stores.Prices.Quotes().Single().ObservedAt);
    }

    [Fact]
    public async Task A_blueprint_original_is_valued_by_the_ccp_average_and_its_order_book_is_not_read()
    {
        _stores.Types.Save(AssetSamples.Type(1000, categoryId: 9));
        Reply(Averages);

        await Source(1000).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Single(_esi.Server.Requests);
    }

    [Fact]
    public async Task A_timed_out_order_book_keeps_its_last_price_while_the_other_types_are_read()
    {
        _esi.Server.ReplyTo("type_id=34", () => throw new TaskCanceledException());
        ReplyTo(35, """[{"order_id":2,"type_id":35,"location_id":60003760,"is_buy_order":false,"price":8.00}]""");
        Reply("""[{"type_id":35,"average_price":7.9,"adjusted_price":3.0}]""");

        var result = await Source(34, 35).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.False(result.IsComplete);
        Assert.Null(_stores.Prices.Book().Find(34));
        Assert.Equal(8m, _stores.Prices.Book().Find(35)!.Price);
    }

    [Fact]
    public async Task Repeated_timeouts_fail_the_step_with_a_retry_time()
    {
        int[] typeIds = [34, 35, 36, 37, 38];

        foreach (var typeId in typeIds)
        {
            _esi.Server.ReplyTo("type_id=" + typeId.ToString(CultureInfo.InvariantCulture), () => throw new TaskCanceledException());
        }

        var error = await Assert.ThrowsAsync<EsiException>(() => Source(typeIds).RunAsync(_context, TestContext.Current.CancellationToken));

        Assert.Equal(EsiErrorKind.Timeout, error.Kind);
        Assert.Equal(_esi.Clock.GetUtcNow().AddMinutes(1), error.RetryAt);
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private JitaPriceSource Source(params int[] typeIds)
    {
        return new JitaPriceSource(_stores.Prices, "mining-prices", DataModule.Mining, _ => typeIds, _esi.Clock);
    }

    private void Reply(string body)
    {
        _esi.Server.Reply(() => Response(body));
    }

    private void ReplyTo(int typeId, string body)
    {
        _esi.Server.ReplyTo("type_id=" + typeId.ToString(CultureInfo.InvariantCulture), () => Response(body));
    }

    private static HttpResponseMessage Response(string body)
    {
        var response = EsiFixture.Json(body);
        response.Headers.Add("X-Pages", "1");
        response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromMinutes(5) };

        return response;
    }
}
