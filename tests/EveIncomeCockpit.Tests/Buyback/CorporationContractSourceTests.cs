using EveIncomeCockpit.Core.Corporation;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Corporation;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Buyback;

public sealed class CorporationContractSourceTests : IDisposable
{
    private const string Character = "90000001";
    private const long Corporation = 98_000_001;
    private const long Member = 91_000_002;

    private readonly EsiFixture _esi = new();
    private readonly BuybackStores _buyback;
    private readonly CorporationStore _corporation;
    private readonly LocationNameStore _locations;

    public CorporationContractSourceTests()
    {
        _buyback = BuybackStores.Open(_esi.DatabasePath, _esi.Clock);
        _corporation = new CorporationStore(_esi.DatabasePath);
        _locations = new LocationNameStore(_esi.DatabasePath);
    }

    [Fact]
    public async Task A_finance_role_reads_the_members_item_exchanges_to_the_corporation_with_items_and_names()
    {
        Grant(["Accountant"]);
        _esi.Server.Reply(() => EsiFixture.Json($"[{Contract(1, Member, "item_exchange", false)},{Contract(2, Member, "courier", false)},{Contract(3, Member, "item_exchange", true)}]"));
        _esi.Server.Reply(() => EsiFixture.Json("""[{"record_id":1,"type_id":34,"quantity":1000,"is_included":true,"is_singleton":false}]"""));
        _esi.Server.Reply(() => EsiFixture.Json("""{"name":"Member One","corporation_id":98000001}"""));
        _esi.Server.Reply(() => EsiFixture.Json("""{"name":"Jita IV - Moon 4 - Caldari Navy Assembly Plant","station_id":60003760}"""));

        await RunAsync();

        var stored = Assert.Single(_buyback.Contracts.All());
        Assert.Equal((1L, Corporation, 34), (stored.Contract.ContractId, stored.CorporationId, stored.Items!.Single().TypeId));
        Assert.Equal("Member One", _buyback.Names.All()[Member]);
        Assert.StartsWith("Jita IV", _locations.All()[60003760], StringComparison.Ordinal);
        Assert.EndsWith("/corporations/98000001/contracts", _esi.Server.Requests[0].RequestUri!.AbsolutePath, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_a_finance_role_nothing_is_asked()
    {
        Grant(["Station_Manager"]);

        await RunAsync();

        Assert.Empty(_esi.Server.Requests);
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private void Grant(IReadOnlyList<string> roles)
    {
        _corporation.SaveAccess(new CorporationAccess(90_000_001, Corporation, "Corp", roles, CorporationRoles.OpensFinances(roles), _esi.Clock.GetUtcNow()));
    }

    private static string Contract(long id, long issuer, string type, bool forCorporation)
    {
        return $$"""
            {"contract_id":{{id}},"type":"{{type}}","status":"outstanding","issuer_id":{{issuer}},"issuer_corporation_id":{{Corporation}},
             "assignee_id":{{Corporation}},"acceptor_id":0,"for_corporation":{{(forCorporation ? "true" : "false")}},"price":900000,"reward":0,"collateral":0,
             "date_issued":"2026-12-01T10:00:00Z","date_expired":"2026-12-15T10:00:00Z","start_location_id":60003760,
             "title":"https://janice.e-351.com/a/abc","availability":"personal","days_to_complete":0,"volume":10}
            """;
    }

    private async Task RunAsync()
    {
        await new CorporationContractSource(_buyback.Contracts, _corporation, _buyback.Names, _locations, _esi.Clock)
            .RunAsync(new SyncSourceContext(Character, _esi.Client, _esi.Pages), TestContext.Current.CancellationToken);
    }
}
