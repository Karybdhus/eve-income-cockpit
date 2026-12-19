using System.Net;

using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;
using EveIncomeCockpit.Tests.Industry;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class StructureNameSourceTests : IDisposable
{
    private const string Character = "90000001";
    private const long Athanor = 1_035_000_000_001;
    private const long Sotiyo = 1_035_000_000_002;

    private readonly EsiFixture _esi = new();
    private readonly AssetModuleStores _stores;
    private readonly IndustryJobStore _jobs;
    private readonly SyncSourceContext _context;

    public StructureNameSourceTests()
    {
        _stores = AssetModuleFixture.Stores(_esi.DatabasePath);
        _jobs = new IndustryJobStore(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    [Fact]
    public async Task Structures_where_assets_or_jobs_are_get_name_type_and_system_with_the_characters_token()
    {
        _stores.Assets.SaveScan(Character, AssetSamples.At, [AssetSamples.Inside(1, 34, Athanor, "Hangar", 10), AssetSamples.InStation(2, 34, 1)]);
        _jobs.SaveObserved(Character, AssetSamples.At, [IndustrySamples.Job(7, AssetSamples.At, station: Sotiyo)]);
        _esi.Server.Reply(() => EsiFixture.Json("""{"name":"Home - Athanor","owner_id":1,"solar_system_id":30000142,"type_id":35835}"""));
        _esi.Server.Reply(() => EsiFixture.Json("""{"name":"Forge - Sotiyo","owner_id":1,"solar_system_id":30000142}"""));
        _esi.Server.Reply(() => EsiFixture.Json("""{"name":"Jita","security_status":0.9459131360054016,"system_id":30000142}"""));

        await RunAsync();

        Assert.Equal("Home - Athanor", _stores.Locations.All()[Athanor]);
        Assert.Equal("Forge - Sotiyo", _stores.Locations.All()[Sotiyo]);
        Assert.Equal(new StructureFacts(35835, 30000142), _stores.Locations.StructureFacts()[Athanor]);
        Assert.Equal(new StructureFacts(null, 30000142), _stores.Locations.StructureFacts()[Sotiyo]);
        Assert.Equal(0.9459131360054016m, _stores.Locations.Securities()[30000142]);
        Assert.Equal("Jita", _stores.Locations.All()[30000142]);
        Assert.Equal(3, _esi.Server.Requests.Count);
        Assert.NotNull(_esi.Server.Requests[0].Headers.Authorization);
        Assert.Null(_esi.Server.Requests[2].Headers.Authorization);
    }

    [Fact]
    public async Task A_structure_named_before_types_were_kept_is_read_once_more_for_its_type_and_system()
    {
        _stores.Locations.Save(Sotiyo, "Forge - Sotiyo");
        _stores.Locations.SaveSystem(30000142, "Jita", 0.9m);
        _jobs.SaveObserved(Character, AssetSamples.At, [IndustrySamples.Job(7, AssetSamples.At, station: Sotiyo)]);
        _esi.Server.Reply(() => EsiFixture.Json("""{"name":"Forge - Sotiyo","owner_id":1,"solar_system_id":30000142,"type_id":35827}"""));

        await RunAsync();
        await RunAsync();

        Assert.Single(_esi.Server.Requests);
        Assert.Equal(35827, _stores.Locations.StructureFacts()[Sotiyo].TypeId);
    }

    // A buyback contract the character sent from a structure names that structure too.
    [Fact]
    public async Task Structures_the_character_sent_contracts_from_are_named()
    {
        _esi.Server.Reply(() => EsiFixture.Json("""{"name":"Home - Athanor","owner_id":1,"solar_system_id":30000142,"type_id":35835}"""));
        _esi.Server.Reply(() => EsiFixture.Json("""{"name":"Jita","security_status":0.9,"system_id":30000142}"""));

        await new StructureNameSource(_stores.Locations, _stores.Assets, _stores.Orders, _jobs, _esi.Clock, contractStarts: _ => [Athanor, 60003760])
            .RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Equal("Home - Athanor", _stores.Locations.All()[Athanor]);
        Assert.Equal(2, _esi.Server.Requests.Count);
    }

    [Fact]
    public async Task A_refused_structure_is_asked_again_only_after_a_week()
    {
        _stores.Assets.SaveScan(Character, AssetSamples.At, [AssetSamples.Inside(1, 34, Athanor, "Hangar", 10)]);
        _esi.Server.Reply(() => EsiFixture.Json("""{"error":"Forbidden"}""", HttpStatusCode.Forbidden));

        await RunAsync();
        _esi.Clock.Advance(TimeSpan.FromDays(6));
        await RunAsync();

        Assert.Single(_esi.Server.Requests);
        Assert.False(_stores.Locations.All().ContainsKey(Athanor));
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private async Task RunAsync()
    {
        await new StructureNameSource(_stores.Locations, _stores.Assets, _stores.Orders, _jobs, _esi.Clock)
            .RunAsync(_context, TestContext.Current.CancellationToken);
    }
}
