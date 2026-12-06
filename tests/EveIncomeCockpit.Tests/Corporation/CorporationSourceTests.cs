using System.Net;
using System.Net.Http.Headers;

using EveIncomeCockpit.Infrastructure.Corporation;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Corporation;

public sealed class CorporationSourceTests : IDisposable
{
    private const string Character = "90000001";
    private const long Corp = 98000001;

    private readonly EsiFixture _esi = new();
    private readonly CorporationStore _store;
    private readonly SyncSourceContext _context;

    public CorporationSourceTests()
    {
        _store = new CorporationStore(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    [Fact]
    public async Task A_director_reads_division_names_balances_and_every_division_journal()
    {
        ReplyCharacterAndCorporation();
        Reply("""{"roles":["Director"]}""");
        Reply("""{"hangar":[],"wallet":[{"division":1},{"division":2,"name":"Buyback"}]}""");
        Reply("""[{"division":1,"balance":1000.5},{"division":2,"balance":250}]""");
        Reply("""[{"id":11,"date":"2026-12-09T10:00:00Z","ref_type":"player_donation","amount":500,"first_party_id":90000001,"second_party_id":98000001,"description":"x"}]""");

        for (var division = 2; division <= 7; division++)
        {
            Reply("[]");
        }

        await new CorporationSource(_store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        var access = Assert.Single(_store.Accesses());
        Assert.True(access.OpensFinances);
        Assert.Equal("Test Corp", access.CorporationName);
        var divisions = _store.Divisions(Corp);
        Assert.Equal((null, 1000.5m), (divisions[0].Name, divisions[0].Balance));
        Assert.Equal(("Buyback", 250m), (divisions[1].Name, divisions[1].Balance));
        Assert.Null(divisions[6].Balance);
        var entry = Assert.Single(_store.Journal(Corp));
        Assert.Equal((1, 500m), (entry.Division, entry.Amount));
    }

    // Division take roles do not open the wallets: nothing beyond the role check is requested.
    [Fact]
    public async Task A_member_without_a_finance_role_reads_nothing_of_the_corporation()
    {
        ReplyCharacterAndCorporation();
        Reply("""{"roles":["Hangar_Take_1","Station_Manager"]}""");

        await new CorporationSource(_store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.False(Assert.Single(_store.Accesses()).OpensFinances);
        Assert.Equal(3, _esi.Server.Requests.Count);
    }

    [Fact]
    public async Task A_refused_wallet_request_withdraws_the_stored_access()
    {
        ReplyCharacterAndCorporation();
        Reply("""{"roles":["Accountant"]}""");
        _esi.Server.Reply(() => EsiFixture.Json("""{"error":"forbidden"}""", HttpStatusCode.Forbidden));

        await Assert.ThrowsAsync<EsiException>(
            () => new CorporationSource(_store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken));

        Assert.False(Assert.Single(_store.Accesses()).OpensFinances);
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private void ReplyCharacterAndCorporation()
    {
        Reply("""{"corporation_id":98000001,"name":"Alpha"}""");
        Reply("""{"name":"Test Corp","ticker":"TEST"}""");
    }

    private void Reply(string body)
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json(body);
            response.Headers.Add("X-Pages", "1");
            response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromMinutes(5) };

            return response;
        });
    }
}
