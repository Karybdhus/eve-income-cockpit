using System.IO.Compression;
using System.Net;
using System.Text;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Colonies;
using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Tests.Industry;

public sealed class StaticDataUpdateTests : IDisposable
{
    private static readonly long Newer = new[] { RecipeCatalog.ShippedBuild, ItemGroupCatalog.ShippedBuild, PlanetSchematicCatalog.ShippedBuild }.Max() + 5;

    private readonly string _folder = Directory.CreateTempSubdirectory("eic-static-").FullName;

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task Before_the_first_table_wise_update_a_newer_build_is_offered_and_an_older_one_is_not()
    {
        Assert.Equal(Newer, await Updater(new SdeServer(Newer)).NewerBuildAsync(CancellationToken.None));
        Assert.Null(await Updater(new SdeServer(RecipeCatalog.ShippedBuild)).NewerBuildAsync(CancellationToken.None));
        Assert.Null(await Updater(new SdeServer(Newer) { Status = HttpStatusCode.ServiceUnavailable }).NewerBuildAsync(CancellationToken.None));
    }

    [Fact]
    public async Task The_first_update_installs_every_file_and_removes_the_download()
    {
        var groups = new ItemGroupLibrary(_folder);
        var schematics = new PlanetSchematicLibrary(_folder);
        var library = new RecipeLibrary(_folder);

        await Updater(new SdeServer(Newer), library, groups, schematics).DownloadAsync(CancellationToken.None);

        Assert.Equal(Newer, library.Build);
        Assert.Equal([new ItemGroup(101, 18, "Mining Drone", "Bergbaudrohne")], groups.Current);
        Assert.Equal(new SchematicItem(9832, 5), Assert.Single(schematics.Current.Values).Output);
        Assert.Equal(
            [ItemGroupLibrary.FileName, PlanetSchematicLibrary.FileName, RecipeLibrary.FileName, SdeTableVersions.FileName],
            Directory.GetFiles(_folder).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_later_release_fetches_only_the_tables_that_changed()
    {
        var first = new SdeServer(Newer);
        await Updater(first, new RecipeLibrary(_folder), new ItemGroupLibrary(_folder), new PlanetSchematicLibrary(_folder))
            .DownloadAsync(CancellationToken.None);
        var later = new SdeServer(Newer + 1);
        later.Change("planetSchematics", SdeSamples.Schematic.Replace("\"quantity\": 5", "\"quantity\": 6", StringComparison.Ordinal));
        var schematics = new PlanetSchematicLibrary(_folder);
        var updater = Updater(later, new RecipeLibrary(_folder), new ItemGroupLibrary(_folder), schematics);

        Assert.Equal(Newer + 1, await updater.NewerBuildAsync(CancellationToken.None));
        await updater.DownloadAsync(CancellationToken.None);

        Assert.Equal(["_sde", "planetSchematics"], later.FetchedTables.Order(StringComparer.Ordinal));
        Assert.Equal(new SchematicItem(9832, 6), Assert.Single(schematics.Current.Values).Output);
    }

    [Fact]
    public async Task A_release_without_changes_in_the_used_tables_is_not_offered()
    {
        await Updater(new SdeServer(Newer), new RecipeLibrary(_folder)).DownloadAsync(CancellationToken.None);

        Assert.Null(await Updater(new SdeServer(Newer + 1), new RecipeLibrary(_folder)).NewerBuildAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Gzip_tables_are_unpacked_and_the_progress_reaches_all()
    {
        var reported = new List<int>();
        var library = new RecipeLibrary(_folder);

        await Updater(new SdeServer(Newer) { Gzip = true }, library).DownloadAsync(new SynchronousProgress(reported.Add), CancellationToken.None);

        Assert.Equal(Newer, library.Build);
        Assert.Equal(100, reported[^1]);
    }

    [Fact]
    public async Task A_file_the_tables_no_longer_fit_stays_in_use_and_is_offered_again()
    {
        var server = new SdeServer(Newer);
        server.Change("planetSchematics", """{"_key": 66}""");
        var schematics = new PlanetSchematicLibrary(_folder);

        await Updater(server, new RecipeLibrary(_folder), schematics).DownloadAsync(CancellationToken.None);

        Assert.Equal(68, schematics.Current.Count);
        Assert.Equal(Newer, await Updater(server, new RecipeLibrary(_folder), schematics).NewerBuildAsync(CancellationToken.None));
    }

    // Single tables name their id after the table ("groupID") where the full export says "_key".
    [Fact]
    public async Task Tables_with_named_ids_are_read_like_the_full_export()
    {
        var server = new SdeServer(Newer);
        server.Change("categories", """{"categoryID": 18, "published": true}""");
        server.Change("groups", """{"groupID": 101, "categoryID": 18, "name": {"en": "Mining Drone", "de": "Bergbaudrohne"}, "published": true}""");
        server.Change("planetSchematics", SdeSamples.Schematic.Replace("\"_key\": 66", "\"schematicID\": 66", StringComparison.Ordinal)
            .Replace("\"_key\"", "\"typeID\"", StringComparison.Ordinal));
        var groups = new ItemGroupLibrary(_folder);
        var schematics = new PlanetSchematicLibrary(_folder);

        await Updater(server, new RecipeLibrary(_folder), groups, schematics).DownloadAsync(CancellationToken.None);

        Assert.Equal([new ItemGroup(101, 18, "Mining Drone", "Bergbaudrohne")], groups.Current);
        Assert.Equal([new SchematicItem(2390, 40), new SchematicItem(3645, 40)], Assert.Single(schematics.Current.Values).Inputs);
    }

    [Fact]
    public async Task A_failed_download_keeps_the_files_in_use()
    {
        var library = new RecipeLibrary(_folder);
        var updater = Updater(new SdeServer(Newer) { MissingTable = "blueprints" }, library);

        await Assert.ThrowsAsync<HttpRequestException>(() => updater.DownloadAsync(CancellationToken.None));

        Assert.Equal(RecipeCatalog.ShippedBuild, library.Build);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    private RecipeUpdater Updater(SdeServer server, RecipeLibrary? library = null, params IStaticDataFile[] files)
    {
        return new RecipeUpdater(new HttpClient(server), library ?? new RecipeLibrary(_folder), files);
    }

    private sealed class SynchronousProgress(Action<int> report) : IProgress<int>
    {
        public void Report(int value)
        {
            report(value);
        }
    }

    // Serves the release listing and its tables; a table's version is the hash of its content, as at CCP.
    private sealed class SdeServer(long build) : HttpMessageHandler
    {
        private const string Base = "https://sde.evetech.net/tranquility/";

        private readonly Dictionary<string, string> _tables = SdeSamples.Tables(build);

        public HttpStatusCode Status { get; init; } = HttpStatusCode.OK;

        public bool Gzip { get; init; }

        public string? MissingTable { get; init; }

        public List<string> FetchedTables { get; } = [];

        public void Change(string table, string content)
        {
            _tables[table] = content + "\n";
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.AbsoluteUri;

            if (Status != HttpStatusCode.OK)
            {
                return Task.FromResult(new HttpResponseMessage(Status));
            }

            if (url == Base + "latest/")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Listing()) });
            }

            var table = url[(Base.Length + "release/".Length)..^".jsonl".Length];
            FetchedTables.Add(table);

            return Task.FromResult(table == MissingTable
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = Content(_tables[table]) });
        }

        private ByteArrayContent Content(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);

            if (!Gzip)
            {
                return new ByteArrayContent(bytes);
            }

            using var packed = new MemoryStream();

            using (var gzip = new GZipStream(packed, CompressionMode.Compress, leaveOpen: true))
            {
                gzip.Write(bytes);
            }

            var content = new ByteArrayContent(packed.ToArray());
            content.Headers.ContentEncoding.Add("gzip");

            return content;
        }

        private string Listing()
        {
            var tables = string.Join(", ", _tables.Select(table =>
                $"\"{table.Key}\": {{\"version\": \"{Version(table.Value)}\", \"jsonl\": {{\"url\": \"{Base}release/{table.Key}.jsonl\"}}}}"));

            return $"{{\"release\": \"r{build}\", \"buildNumber\": {build}, \"tables\": {{{tables}}}}}";
        }

        private static string Version(string content)
        {
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(content)));
        }
    }
}
