using System.Globalization;
using System.Net.Http.Headers;

using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Loyalty;

public sealed class LoyaltyPointsSourceTests : IDisposable
{
    private const string Character = "90000001";

    private readonly EsiFixture _esi = new();
    private readonly LoyaltyStore _store;
    private readonly SyncSourceContext _context;

    public LoyaltyPointsSourceTests()
    {
        _store = new LoyaltyStore(_esi.DatabasePath);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    // Each new answer is a snapshot; an empty list is a read too: no corporation had points.
    [Fact]
    public async Task Every_new_answer_becomes_a_snapshot_also_an_empty_one()
    {
        var source = new LoyaltyPointsSource(_store);
        Reply("[]");
        Reply("""[{"corporation_id":1000125,"loyalty_points":12000},{"corporation_id":1000180,"loyalty_points":50}]""");

        await source.RunAsync(_context, TestContext.Current.CancellationToken);
        _esi.Clock.Advance(TimeSpan.FromHours(1));
        await source.RunAsync(_context, TestContext.Current.CancellationToken);

        var snapshots = _store.All();
        Assert.Equal(2, snapshots.Count);
        Assert.Empty(snapshots[0].PointsByCorporation);
        Assert.Equal(12_000, snapshots[1].PointsOf(LoyaltyInflow.Concord));
        Assert.Equal(12_000, LoyaltyInflow.Of(snapshots, LoyaltyInflow.Concord).Single().Points);
    }

    // A still valid cache sends no request and stores nothing new.
    [Fact]
    public async Task A_cached_answer_adds_no_snapshot()
    {
        var source = new LoyaltyPointsSource(_store);
        Reply("""[{"corporation_id":1000125,"loyalty_points":100}]""");

        await source.RunAsync(_context, TestContext.Current.CancellationToken);
        await source.RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Single(_store.All());
    }

    [Fact]
    public async Task A_negative_balance_rejects_the_response()
    {
        Reply("""[{"corporation_id":1000125,"loyalty_points":-1}]""");

        await Assert.ThrowsAsync<SyncImportException>(() => new LoyaltyPointsSource(_store).RunAsync(_context, TestContext.Current.CancellationToken));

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
