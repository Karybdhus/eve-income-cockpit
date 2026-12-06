using System.Globalization;
using System.Net.Http.Headers;

using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Tests.Esi;

namespace EveIncomeCockpit.Tests.Industry;

public sealed class IndustrySourceTests : IDisposable
{
    private const string Character = "90000001";

    private readonly EsiFixture _esi = new();
    private readonly IndustryStores _stores;
    private readonly SyncSourceContext _context;

    public IndustrySourceTests()
    {
        _stores = IndustryStores.Open(_esi.DatabasePath, _esi.Clock);
        _context = new SyncSourceContext(Character, _esi.Client, _esi.Pages);
    }

    [Fact]
    public async Task Completed_jobs_are_requested_and_kept_with_their_details()
    {
        Reply("[" + Job(1, "delivered", cost: "\"cost\":1250.5,", extra: ",\"successful_runs\":10,\"completed_date\":\"2026-12-02T10:00:00Z\"") + "]");

        await new IndustryJobSource(_stores.Jobs, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Equal("include_completed=true", _esi.Server.Requests[0].RequestUri!.Query.TrimStart('?'));
        var job = _stores.Jobs.All().Single();
        Assert.Equal(Character, job.CharacterId);
        Assert.Equal(IndustryJobStatus.Delivered, job.Job.Status);
        Assert.Equal(IndustryActivity.Manufacturing, job.Job.Activity);
        Assert.Equal(1250.5m, job.Job.Cost);
        Assert.Equal(10, job.Job.SuccessfulRuns);
        Assert.Equal(new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero), job.Job.Schedule.Completed);
        Assert.Equal([1001, 2001], _stores.Jobs.TypesOf(Character).Order());
    }

    // ESI forgets jobs after about 30 days; the archive must not.
    [Fact]
    public async Task A_job_dropped_by_esi_stays_and_a_known_job_takes_its_newest_state()
    {
        Reply("[" + Job(1, "active") + "," + Job(2, "active") + "]");
        await new IndustryJobSource(_stores.Jobs, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        _esi.Clock.Advance(TimeSpan.FromHours(1));
        Reply("[" + Job(2, "delivered") + "]");
        await new IndustryJobSource(_stores.Jobs, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        var jobs = _stores.Jobs.All().ToDictionary(stored => stored.Job.JobId, stored => stored.Job);
        Assert.Equal(IndustryJobStatus.Active, jobs[1].Status);
        Assert.Equal(IndustryJobStatus.Delivered, jobs[2].Status);
    }

    [Fact]
    public async Task A_missing_fee_stays_unknown_never_zero()
    {
        Reply("[" + Job(1, "active") + "]");

        await new IndustryJobSource(_stores.Jobs, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Null(_stores.Jobs.All().Single().Job.Cost);
    }

    [Fact]
    public async Task The_blueprint_library_is_replaced_by_each_read()
    {
        Reply("[" + Blueprint(1, -1, 10, 20, -1) + "," + Blueprint(2, -2, 8, 16, 5) + "]");
        await new BlueprintSource(_stores.Blueprints, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        _esi.Clock.Advance(TimeSpan.FromHours(1));
        Reply("[" + Blueprint(2, -2, 8, 16, 4) + "]");
        await new BlueprintSource(_stores.Blueprints, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        var copy = _stores.Blueprints.All()[Character].Single();
        Assert.True(copy.IsCopy);
        Assert.Equal(4, copy.RemainingRuns);
        Assert.Equal(10, _stores.Blueprints.Sightings()[1].Single().MaterialEfficiency);
    }

    [Fact]
    public async Task An_empty_library_is_known_and_a_never_read_one_is_missing()
    {
        Reply("[]");

        await new BlueprintSource(_stores.Blueprints, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken);

        Assert.Empty(_stores.Blueprints.All()[Character]);
        Assert.False(_stores.Blueprints.All().ContainsKey("90000002"));
    }

    [Fact]
    public async Task An_impossible_efficiency_rejects_the_whole_response()
    {
        Reply("[" + Blueprint(1, -1, 10, 20, -1) + "," + Blueprint(2, -1, 11, 20, -1) + "]");

        await Assert.ThrowsAsync<SyncImportException>(
            () => new BlueprintSource(_stores.Blueprints, _esi.Clock).RunAsync(_context, TestContext.Current.CancellationToken));
        Assert.Empty(_stores.Blueprints.All());
    }

    public void Dispose()
    {
        _esi.Dispose();
    }

    private static string Job(long id, string status, string cost = "", string extra = "")
    {
        return $$"""
            {"job_id":{{id}},"installer_id":90000001,"activity_id":1,"status":"{{status}}","blueprint_id":5{{id}},"blueprint_type_id":1001,
             "blueprint_location_id":60003760,"facility_id":60003760,"station_id":60003760,"output_location_id":60003760,"runs":10,
             "product_type_id":2001,{{cost}}"start_date":"2026-12-01T10:00:00Z","end_date":"2026-12-02T10:00:00Z","duration":86400{{extra}}}
            """;
    }

    private static string Blueprint(long id, int quantity, int me, int te, int runs)
    {
        return $$"""
            {"item_id":{{id}},"type_id":1001,"location_id":60003760,"location_flag":"Hangar","quantity":{{quantity}},
             "material_efficiency":{{me}},"time_efficiency":{{te}},"runs":{{runs}}}
            """;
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
