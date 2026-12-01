using System.Diagnostics;
using System.Net.Http.Headers;

using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;

namespace EveIncomeCockpit.App;

/// <summary>
/// Composition root: creates the long-lived services once at startup.
/// </summary>
public sealed class AppServices : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly SigningKeyCache _signingKeys;

    public AppServices(string databasePath, TimeProvider timeProvider)
    {
        DatabasePath = databasePath;
        Migrator = new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(timeProvider));
        _httpClient = CreateHttpClient();
        _signingKeys = new SigningKeyCache(_httpClient, timeProvider);

        var options = EveAppRegistration.Options;
        var tokens = new TokenClient(_httpClient, options, timeProvider);
        var validator = new AccessTokenValidator(options, timeProvider);

        Settings = new AppSettingsStore(databasePath, timeProvider);
        Characters = new CharacterStore(databasePath, timeProvider);
        Modules = new CharacterModuleStore(databasePath, timeProvider);
        Login = new CharacterLogin(new CharacterLoginServices(
            options,
            new LoopbackCallback(options),
            OpenInBrowser,
            tokens,
            _signingKeys.GetAsync,
            validator,
            Characters,
            Modules));
    }

    public string DatabasePath { get; }

    public DatabaseMigrator Migrator { get; }

    public AppSettingsStore Settings { get; }

    public CharacterStore Characters { get; }

    public CharacterModuleStore Modules { get; }

    public CharacterLogin Login { get; }

    public void Dispose()
    {
        _signingKeys.Dispose();
        _httpClient.Dispose();
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("EveIncomeCockpit", "0.1"));
        client.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("(+https://github.com/Karybdhus/eve-income-cockpit)"));

        return client;
    }

    private static void OpenInBrowser(Uri url)
    {
        using var process = Process.Start(new ProcessStartInfo(url.ToString()) { UseShellExecute = true });
    }
}
