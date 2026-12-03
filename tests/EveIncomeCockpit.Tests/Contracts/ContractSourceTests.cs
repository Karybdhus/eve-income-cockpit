using System.Globalization;
using System.Net;
using System.Net.Http.Headers;

using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Contracts;

public sealed class ContractSourceTests : IDisposable
{
    private const string Character = "90000001";

    private readonly EsiFixture _esi = new();
    private readonly ContractStore _store;
    private readonly SyncSourceContext _context;

    public ContractSourceTests()
    {
        _store = new ContractStore(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    [Fact]
    public async Task Contracts_are_archived_and_items_of_open_contracts_are_read_first()
    {
        Reply(pages: 1, "[" + Header(1, "finished", "2026-11-01T00:00:00Z") + "," + Header(2, "outstanding", "2026-10-01T00:00:00Z") + "]");
        Reply(pages: 1, """[{"record_id":7,"type_id":1230,"quantity":100,"is_included":true,"is_singleton":false}]""");
        Reply(pages: 1, """[{"record_id":8,"type_id":34,"quantity":5,"is_included":true,"is_singleton":false}]""");

        var result = await Source().RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.True(result.IsComplete);
        Assert.EndsWith("/contracts/2/items", _esi.Server.Requests[1].RequestUri!.AbsolutePath, StringComparison.Ordinal);
        var stored = _store.All().ToDictionary(pair => pair.Contract.ContractId);
        Assert.Equal(1230, stored[2].Items!.Single().TypeId);
        Assert.Equal(ContractStatus.Finished, stored[1].Contract.Status);
    }

    [Fact]
    public async Task Missing_items_are_unavailable_never_an_empty_list_and_not_read_again()
    {
        Reply(pages: 1, "[" + Header(1, "finished", "2026-11-01T00:00:00Z") + "]");
        _esi.Server.Reply(() => EsiFixture.Json("""{"error":"Contract not found"}""", HttpStatusCode.NotFound));
        await Source().RunAsync(_context, TestContext.Current.CancellationToken);

        _esi.Clock.Advance(TimeSpan.FromHours(1));
        Reply(pages: 1, "[" + Header(1, "finished", "2026-11-01T00:00:00Z") + "]");
        await Source().RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Null(_store.All().Single().Items);
        Assert.Equal(3, _esi.Server.Requests.Count);
    }

    [Fact]
    public async Task A_contract_dropped_from_the_esi_list_stays_in_the_archive()
    {
        Reply(pages: 1, "[" + Header(1, "finished", "2026-11-01T00:00:00Z", type: "courier") + "]");
        await Source().RunAsync(_context, TestContext.Current.CancellationToken);

        _esi.Clock.Advance(TimeSpan.FromHours(1));
        Reply(pages: 1, "[]");
        await Source().RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Single(_store.All());
        Assert.NotNull(_store.ConfirmedAt(Character));
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private ContractSource Source()
    {
        return new ContractSource(_store, _esi.Clock);
    }

    private static string Header(long id, string status, string issued, string type = "item_exchange")
    {
        return $$"""
            {"contract_id":{{id}},"type":"{{type}}","status":"{{status}}","issuer_id":90000001,"issuer_corporation_id":500,
             "assignee_id":500,"acceptor_id":0,"for_corporation":false,"availability":"personal","price":100,"reward":0,
             "collateral":0,"date_issued":"{{issued}}","date_expired":"2026-12-30T00:00:00Z","title":""}
            """;
    }

    private void Reply(int pages, string body)
    {
        _esi.Server.Reply(() =>
        {
            var response = EsiFixture.Json(body);
            response.Headers.Add("X-Pages", pages.ToString(CultureInfo.InvariantCulture));
            response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromMinutes(5) };

            return response;
        });
    }
}
