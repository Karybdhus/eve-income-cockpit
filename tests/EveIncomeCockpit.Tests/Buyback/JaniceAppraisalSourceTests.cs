using System.Net;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Buyback;

public sealed class JaniceAppraisalSourceTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly ScriptedServer _janice = new();
    private readonly HttpClient _http;
    private readonly ManualClock _clock = new();
    private readonly JaniceKeyStore _keys;
    private readonly BuybackStores _buyback;
    private readonly List<string> _titles = [];

    public JaniceAppraisalSourceTests()
    {
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(_clock)).Migrate(_database.FilePath);
        _http = new HttpClient(_janice);
        _keys = new JaniceKeyStore(new AppSettingsStore(_database.FilePath, _clock), new PlainCipher());
        _buyback = BuybackStores.Open(_database.FilePath, _clock);
    }

    [Fact]
    public async Task The_appraisal_an_open_contract_links_to_is_read_once()
    {
        _keys.Save("test-key");
        _titles.Add("Buyback https://janice.e-351.com/a/abc");
        _janice.Reply(() => EsiFixture.Json(JaniceJsonTests.Appraisal("immediate")));
        var source = Source();

        var first = await source.RunAsync(Context(), TestContext.Current.CancellationToken);
        await source.RunAsync(Context(), TestContext.Current.CancellationToken);

        Assert.True(first.IsComplete);
        Assert.Single(_janice.Requests);
        Assert.Equal(1_000_000.5m, _buyback.Appraisals.All()["abc"].RawBuyValue);
    }

    [Fact]
    public async Task Without_a_janice_key_nothing_is_asked()
    {
        _titles.Add("Buyback https://janice.e-351.com/a/abc");

        var result = await Source().RunAsync(Context(), TestContext.Current.CancellationToken);

        Assert.True(result.IsComplete);
        Assert.Empty(_janice.Requests);
    }

    // Every character runs this source; an appraisal Janice cannot answer must not be asked once per character.
    [Fact]
    public async Task An_unreadable_appraisal_waits_half_an_hour_before_it_is_asked_again()
    {
        _keys.Save("test-key");
        _titles.Add("Buyback https://janice.e-351.com/a/abc");
        _janice.Reply(() => EsiFixture.Json("{}", HttpStatusCode.NotFound));
        _janice.Reply(() => EsiFixture.Json(JaniceJsonTests.Appraisal("immediate")));
        var source = Source();

        var failed = await source.RunAsync(Context(), TestContext.Current.CancellationToken);
        await source.RunAsync(Context(), TestContext.Current.CancellationToken);
        _clock.Advance(TimeSpan.FromMinutes(31));
        await source.RunAsync(Context(), TestContext.Current.CancellationToken);

        Assert.False(failed.IsComplete);
        Assert.Equal(2, _janice.Requests.Count);
        Assert.Contains("abc", _buyback.Appraisals.All().Keys);
    }

    public void Dispose()
    {
        _http.Dispose();
        _janice.Dispose();
        _database.Dispose();
    }

    private JaniceAppraisalSource Source()
    {
        var janice = new JaniceClient(_http, _keys, _buyback.Appraisals, _clock);

        return new JaniceAppraisalSource(janice, "buyback-appraisals", DataModule.Contracts, () => _titles, _clock);
    }

    private static SyncSourceContext Context()
    {
        return new SyncSourceContext("1", null!, null!);
    }
}
