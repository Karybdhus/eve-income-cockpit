using System.Net;
using System.Text;
using System.Text.Json;

using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Sso;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Characters;

/// <summary>
/// A migrated database plus a fake CCP: the next token response is a JWT signed with a test key.
/// </summary>
internal sealed class LoginFixture : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly TestJwt _jwt = new();
    private readonly FakeTokenEndpoint _endpoint = new();

    public LoginFixture()
    {
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(Clock)).Migrate(_database.FilePath);
        Characters = new CharacterStore(_database.FilePath, Clock);
        Modules = new CharacterModuleStore(_database.FilePath, Clock);
        Tokens = new TokenClient(new HttpClient(_endpoint), Options, Clock);
        Validator = new AccessTokenValidator(Options, Clock);
    }

    public static SsoOptions Options { get; } = new("test-client-id");

    public FixedTimeProvider Clock { get; } = new();

    public CharacterStore Characters { get; }

    public CharacterModuleStore Modules { get; }

    public TokenClient Tokens { get; }

    public AccessTokenValidator Validator { get; }

    public List<Uri> OpenedUrls { get; } = [];

    public string DatabasePath => _database.FilePath;

    public int TokenRequests => _endpoint.Requests;

    public CharacterLogin Login()
    {
        return new CharacterLogin(new CharacterLoginServices(
            Options,
            new ImmediateCodeSource(),
            OpenedUrls.Add,
            Tokens,
            KeysAsync,
            Validator,
            Characters,
            Modules));
    }

    public Task<SigningKeys> KeysAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(_jwt.Keys);
    }

    /// <summary>The next token response from the fake CCP.</summary>
    public void NextToken(string characterId = "90000001", string owner = "owner-hash", params string[] scopes)
    {
        var claims = TestJwt.ValidClaims(Clock.GetUtcNow());
        claims["sub"] = "CHARACTER:EVE:" + characterId;
        claims["owner"] = owner;
        claims["scp"] = scopes;
        _endpoint.NextAccessToken = _jwt.Sign(claims);
    }

    public void Dispose()
    {
        _jwt.Dispose();
        _endpoint.Dispose();
        _database.Dispose();
    }

    private sealed class ImmediateCodeSource : IAuthorizationCodeSource
    {
        public Task<string> WaitForCodeAsync(string expectedState, CancellationToken cancellationToken)
        {
            return Task.FromResult("synthetic-code");
        }
    }

    private sealed class FakeTokenEndpoint : HttpMessageHandler
    {
        public string NextAccessToken { get; set; } = "";

        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            var body = JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["access_token"] = NextAccessToken,
                ["refresh_token"] = "synthetic-refresh-" + Requests,
                ["expires_in"] = 1199,
            });

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }
}
