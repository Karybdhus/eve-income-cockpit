using System.Net;

using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Esi;

/// <summary>
/// An ESI client against a scripted server, a migrated temporary database and a clock the test moves.
/// </summary>
internal sealed class EsiFixture : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly HttpClient _http;

    public EsiFixture()
    {
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(Clock)).Migrate(_database.FilePath);
        _http = new HttpClient(Server);

        var options = new EsiOptions();
        Cache = new EsiCacheStore(_database.FilePath);
        Blocks = new EsiRateBlockStore(_database.FilePath);
        Pacer = new EsiPacer(options.ContractSpacing, Clock, RecordDelay);

        var services = new EsiClientServices(Cache, new EsiRateGuard(Blocks, Clock), Pacer, IssueToken, Clock);
        Client = new EsiClient(_http, options, services);
        Pages = new EsiPageReader(Client);
    }

    public string DatabasePath => _database.FilePath;

    public ManualClock Clock { get; } = new();

    public ScriptedServer Server { get; } = new();

    public EsiCacheStore Cache { get; }

    public EsiRateBlockStore Blocks { get; }

    public EsiPacer Pacer { get; }

    public EsiClient Client { get; }

    public EsiPageReader Pages { get; }

    public List<TimeSpan> Delays { get; } = [];

    public static EsiRequest Wallet => new("/characters/90000001/wallet", "char-wallet", "90000001");

    public static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK)
    {
        return new HttpResponseMessage(status) { Content = new StringContent(body) };
    }

    public void Dispose()
    {
        _http.Dispose();
        Server.Dispose();
        _database.Dispose();
    }

    private static Task<string> IssueToken(string characterId, CancellationToken cancellationToken)
    {
        return Task.FromResult("token-" + characterId);
    }

    private Task RecordDelay(TimeSpan wait, CancellationToken cancellationToken)
    {
        Delays.Add(wait);
        Clock.Advance(wait);

        return Task.CompletedTask;
    }
}

/// <summary>
/// Answers requests with prepared responses and remembers what was sent. A response tied to a part of the
/// request URI answers that request whatever order parallel requests arrive in; the rest answer in order.
/// </summary>
internal sealed class ScriptedServer : HttpMessageHandler
{
    private readonly Lock _gate = new();
    private readonly Queue<Func<HttpResponseMessage>> _responses = new();
    private readonly List<(string UriPart, Func<HttpResponseMessage> Response)> _tied = [];

    public List<HttpRequestMessage> Requests { get; } = [];

    public void Reply(Func<HttpResponseMessage> response)
    {
        lock (_gate)
        {
            _responses.Enqueue(response);
        }
    }

    public void ReplyTo(string uriPart, Func<HttpResponseMessage> response)
    {
        lock (_gate)
        {
            _tied.Add((uriPart, response));
        }
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return Task.FromResult(Answer(request)());
    }

    private Func<HttpResponseMessage> Answer(HttpRequestMessage request)
    {
        lock (_gate)
        {
            Requests.Add(request);

            var uri = request.RequestUri!.ToString();
            var index = _tied.FindIndex(tied => uri.Contains(tied.UriPart, StringComparison.Ordinal));

            if (index < 0)
            {
                return _responses.Dequeue();
            }

            var response = _tied[index].Response;
            _tied.RemoveAt(index);

            return response;
        }
    }
}

/// <summary>
/// A clock that only moves when the test says so.
/// </summary>
internal sealed class ManualClock : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow()
    {
        return _now;
    }

    public void Advance(TimeSpan duration)
    {
        _now += duration;
    }
}
