using System.Net.Http.Headers;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Trading;

public sealed class FeeBasisSourceTests : IDisposable
{
    private const string Character = "90000001";

    private readonly EsiFixture _esi = new();
    private readonly FeeBasisStore _store;
    private readonly SyncSourceContext _context;

    public FeeBasisSourceTests()
    {
        _store = new FeeBasisStore(_esi.DatabasePath, _esi.Clock);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    [Fact]
    public async Task Skills_and_npc_standings_are_stored_as_one_reading_without_agents()
    {
        Reply("""{"skills":[{"skill_id":3446,"active_skill_level":5,"trained_skill_level":5,"skillpoints_in_skill":256000},{"skill_id":16597,"active_skill_level":4,"trained_skill_level":4,"skillpoints_in_skill":90510}],"total_sp":5000000}""");
        Reply("""[{"from_id":500001,"from_type":"faction","standing":2.5},{"from_id":1000035,"from_type":"npc_corp","standing":-1.25},{"from_id":3008416,"from_type":"agent","standing":9.9}]""");

        var result = await new FeeBasisSource(_store).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.True(result.IsComplete);
        var basis = _store.All()[90000001];
        Assert.Equal((5, 4, 0), (basis.BrokerRelations, basis.AdvancedBrokerRelations, basis.Accounting));
        Assert.Equal(new Dictionary<long, decimal> { [500001] = 2.5m, [1000035] = -1.25m }, basis.Standings);
    }

    [Fact]
    public async Task A_broken_standings_response_keeps_the_previous_reading()
    {
        _store.Save(Character, 3, 2, 1, new Dictionary<long, decimal> { [500001] = 1m });
        Reply("""{"skills":[],"total_sp":0}""");
        Reply("""[{"from_id":500001,"from_type":"faction","standing":42}]""");

        await Assert.ThrowsAsync<SyncImportException>(() => new FeeBasisSource(_store).RunAsync(_context, TestContext.Current.CancellationToken));

        Assert.Equal(3, _store.All()[90000001].BrokerRelations);
    }

    [Fact]
    public async Task Owners_of_order_stations_and_trade_hubs_are_read_once_and_structures_are_skipped()
    {
        var archive = new MarketOrderArchive(_esi.DatabasePath);
        archive.Save(Character, [Order(60003760), Order(1_035_466_617_946)]);
        foreach (var hub in StationOwnerSource.TradeHubs)
        {
            Reply($$"""{"station_id":{{hub}},"name":"Hub","owner":{{(hub == 60003760 ? 1000035 : hub % 1000 + 1000000)}}}""");
            Reply(hub == 60003760 ? """{"name":"Caldari Navy","faction_id":500001}""" : """{"name":"Other"}""");
        }

        await new StationOwnerSource(_store, archive).RunAsync(_context, TestContext.Current.CancellationToken);
        await new StationOwnerSource(_store, archive).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Equal(new StationOwner(60003760, 1000035, 500001), _store.StationOwners()[60003760]);
        Assert.Null(_store.StationOwners()[60008494].FactionId);
        Assert.Equal(StationOwnerSource.TradeHubs.Count * 2, _esi.Server.Requests.Count);
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private static MarketOrder Order(long location)
    {
        return new MarketOrder(1 + location % 1000, 34, location, false, 5m, 10, 10, null, new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
    }

    private void Reply(string body)
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json(body);
            response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromMinutes(5) };

            return response;
        });
    }
}
