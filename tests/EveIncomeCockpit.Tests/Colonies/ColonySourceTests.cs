using System.Net.Http.Headers;

using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Infrastructure.Colonies;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Colonies;

public sealed class ColonySourceTests : IDisposable
{
    private const string Character = "90000001";
    private const string ColonyList = """[{"last_update":"2026-12-10T08:00:00Z","num_pins":3,"owner_id":90000001,"planet_id":40009077,"planet_type":"barren","solar_system_id":30000142,"upgrade_level":4}]""";
    private const string Layout = """
        {"links":[],"routes":[],"pins":[
          {"pin_id":1,"type_id":2848,"latitude":1.0,"longitude":2.0,"expiry_time":"2026-12-11T08:00:00Z","install_time":"2026-12-09T08:00:00Z",
           "extractor_details":{"cycle_time":1800,"head_radius":0.01,"heads":[],"product_type_id":2268,"qty_per_cycle":5000}},
          {"pin_id":2,"type_id":2473,"latitude":1.0,"longitude":2.0,"schematic_id":121,"factory_details":{"schematic_id":121},"last_cycle_start":"2026-12-10T07:45:00Z"},
          {"pin_id":3,"type_id":2541,"latitude":1.0,"longitude":2.0,"contents":[{"amount":400,"type_id":2393}]}]}
        """;

    private readonly EsiFixture _esi = new();
    private readonly ColonyStore _store;
    private readonly SyncSourceContext _context;

    public ColonySourceTests()
    {
        _store = new ColonyStore(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    [Fact]
    public async Task The_colony_list_and_each_layout_are_stored_as_extractors_factories_and_contents()
    {
        Reply(ColonyList);
        Reply(Layout);

        await new ColonySource(_store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        var colony = Assert.Single(_store.All());
        Assert.Equal((40009077L, 30000142L, "barren", 4), (colony.PlanetId, colony.SolarSystemId, colony.PlanetType, colony.UpgradeLevel));
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero), colony.LastUpdate);
        Assert.Equal(2268, colony.Pins[0].ProductTypeId);
        Assert.Equal(new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero), colony.Pins[0].ExpiryTime);
        Assert.Equal(121, colony.Pins[1].SchematicId);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 7, 45, 0, TimeSpan.Zero), colony.Pins[1].LastCycleStart);
        Assert.Equal(new ExtractorRate(TimeSpan.FromMinutes(30), 5000), colony.Pins[0].Extraction);
        Assert.True(colony.CyclesKnown);
        Assert.Equal([new PinContent(2393, 400)], colony.Pins[2].Contents);
        Assert.Equal([2268, 2393], _store.TypesOf(Character).Order());
        Assert.Equal([40009077L, 30000142L], _store.LocationsOf(Character));
    }

    [Fact]
    public async Task Item_names_are_also_looked_up_for_what_the_factories_make_and_use()
    {
        var folder = Directory.CreateTempSubdirectory("eic-schematics-").FullName;
        var store = new ColonyStore(_esi.DatabasePath, new PlanetSchematicLibrary(folder));
        Reply(ColonyList);
        Reply(Layout);

        await new ColonySource(store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Equal([2268, 2393, 3645], store.TypesOf(Character).Order());
        Directory.Delete(folder, recursive: true);
    }

    // ESI lists only current colonies: an abandoned colony disappears with the next read.
    [Fact]
    public async Task A_new_read_replaces_the_characters_colonies()
    {
        Reply(ColonyList);
        Reply(Layout);
        await new ColonySource(_store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        _esi.Clock.Advance(TimeSpan.FromHours(1));
        Reply("[]");
        await new ColonySource(_store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Empty(_store.All());
    }

    [Fact]
    public async Task A_colony_of_another_owner_rejects_the_read_and_keeps_the_previous_colonies()
    {
        Reply(ColonyList);
        Reply(Layout);
        await new ColonySource(_store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        _esi.Clock.Advance(TimeSpan.FromHours(1));
        Reply(ColonyList.Replace("\"owner_id\":90000001", "\"owner_id\":90000002", StringComparison.Ordinal));

        await Assert.ThrowsAsync<SyncImportException>(
            () => new ColonySource(_store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken));

        Assert.Single(_store.All());
    }

    public void Dispose()
    {
        _esi.Dispose();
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
