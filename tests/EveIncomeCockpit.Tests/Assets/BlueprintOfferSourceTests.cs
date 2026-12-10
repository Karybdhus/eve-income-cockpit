using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class BlueprintOfferSourceTests : IDisposable
{
    private const string Contracts = """
        contract_id,date_expired,price,type
        1,2026-12-20T00:00:00Z,300000000.0,item_exchange
        """;

    private const string Items = """
        is_blueprint_copy,is_included,material_efficiency,quantity,time_efficiency,type_id,contract_id
        "",true,10,1,20,681,1
        """;

    private readonly TemporaryDatabase _database = new();
    private readonly ManualClock _clock = new();
    private readonly CountingServer _server = new();
    private readonly HttpClient _http;

    public BlueprintOfferSourceTests()
    {
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(_clock)).Migrate(_database.FilePath);
        _http = new HttpClient(_server);
    }

    public void Dispose()
    {
        _http.Dispose();
        _server.Dispose();
        _database.Dispose();
    }

    // Only the original at exactly the offered research level takes the contract price; the other keeps its type's.
    [Fact]
    public async Task An_owned_original_at_the_offered_research_level_takes_the_contract_price()
    {
        OwnBlueprints(new OwnedBlueprint(7, 681, 1, "Hangar", -1, 10, 20, -1), new OwnedBlueprint(8, 681, 1, "Hangar", -1, 0, 0, -1));

        var result = await Source().RunAsync(Context(), CancellationToken.None);
        var book = new PriceStore(_database.FilePath).Book();

        Assert.True(result.IsComplete);
        Assert.Equal(new UnitPrice(681, 300_000_000m, PriceSource.ContractOffer), book.Find(Item(7)));
        Assert.Null(book.Find(Item(8)));
    }

    [Fact]
    public async Task The_snapshot_is_read_at_most_once_a_day_and_not_without_originals()
    {
        var source = Source();

        await source.RunAsync(Context(), CancellationToken.None);
        Assert.Equal(0, _server.Requests);

        OwnBlueprints(new OwnedBlueprint(7, 681, 1, "Hangar", -1, 10, 20, -1));
        await source.RunAsync(Context(), CancellationToken.None);
        _clock.Advance(TimeSpan.FromHours(23));
        await source.RunAsync(Context(), CancellationToken.None);
        Assert.Equal(1, _server.Requests);

        _clock.Advance(TimeSpan.FromHours(2));
        await source.RunAsync(Context(), CancellationToken.None);
        Assert.Equal(2, _server.Requests);
    }

    [Fact]
    public async Task A_failed_download_keeps_the_last_offers()
    {
        OwnBlueprints(new OwnedBlueprint(7, 681, 1, "Hangar", -1, 10, 20, -1));
        await Source().RunAsync(Context(), CancellationToken.None);
        _clock.Advance(TimeSpan.FromDays(2));
        _server.Fail = true;

        var result = await Source().RunAsync(Context(), CancellationToken.None);

        Assert.False(result.IsComplete);
        Assert.Equal(PriceSource.ContractOffer, new PriceStore(_database.FilePath).Book().Find(Item(7))?.Source);
    }

    private BlueprintOfferSource Source()
    {
        return new BlueprintOfferSource(_http, new BlueprintOfferStore(_database.FilePath), _clock);
    }

    private void OwnBlueprints(params OwnedBlueprint[] blueprints)
    {
        new BlueprintStore(_database.FilePath).Replace("1", _clock.GetUtcNow(), blueprints);
    }

    // The source reads no ESI, so the context only names the character.
    private static SyncSourceContext Context()
    {
        return new SyncSourceContext("1", null!, null!);
    }

    private static AssetItem Item(long itemId)
    {
        return new AssetItem(itemId, 681, 1, AssetLocationKind.Station, "Hangar", 1, true, false);
    }

    private sealed class CountingServer : HttpMessageHandler
    {
        public int Requests { get; private set; }

        public bool Fail { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;

            if (Fail)
            {
                return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable));
            }

            var archive = PublicContractSnapshotTests.Archive(("contracts.csv", Contracts), ("contract_items.csv", Items));

            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StreamContent(archive) });
        }
    }
}
