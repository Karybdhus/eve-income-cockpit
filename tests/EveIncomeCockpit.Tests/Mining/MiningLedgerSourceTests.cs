using System.Globalization;
using System.Net.Http.Headers;

using EveIncomeCockpit.Core.Mining;
using EveIncomeCockpit.Infrastructure.Mining;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Mining;

public sealed class MiningLedgerSourceTests : IDisposable
{
    private const string Character = "90000001";

    private readonly EsiFixture _esi = new();
    private readonly MiningLedgerStore _store;
    private readonly SyncSourceContext _context;

    public MiningLedgerSourceTests()
    {
        _store = new MiningLedgerStore(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    // CCP corrects a day's bucket in place: the newer read replaces it, older buckets ESI no longer lists stay.
    [Fact]
    public async Task A_corrected_bucket_replaces_the_old_quantity_and_older_days_are_kept()
    {
        var source = new MiningLedgerSource(_store, _esi.Clock);
        Reply("""[{"date":"2026-12-01","quantity":1000,"solar_system_id":30000142,"type_id":1230},{"date":"2026-12-02","quantity":500,"solar_system_id":30000142,"type_id":1230}]""");
        Reply("""[{"date":"2026-12-02","quantity":800,"solar_system_id":30000142,"type_id":1230}]""");

        await source.RunAsync(_context, TestContext.Current.CancellationToken);
        _esi.Clock.Advance(TimeSpan.FromHours(1));
        await source.RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Equal(
            [new MiningEntry(90000001, new DateOnly(2026, 12, 1), 30000142, 1230, 1000), new MiningEntry(90000001, new DateOnly(2026, 12, 2), 30000142, 1230, 800)],
            _store.All());
        Assert.Equal([1230], _store.TypesOf(Character));
        Assert.Equal([30000142L], _store.SystemsOf(Character));
    }

    [Fact]
    public async Task A_negative_quantity_rejects_the_response()
    {
        Reply("""[{"date":"2026-12-01","quantity":-5,"solar_system_id":30000142,"type_id":1230}]""");

        await Assert.ThrowsAsync<SyncImportException>(
            () => new MiningLedgerSource(_store, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken));

        Assert.Empty(_store.All());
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
            response.Headers.Add("X-Pages", 1.ToString(CultureInfo.InvariantCulture));
            response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromMinutes(5) };

            return response;
        });
    }
}
