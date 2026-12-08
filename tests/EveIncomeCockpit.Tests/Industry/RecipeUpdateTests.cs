using System.IO.Compression;
using System.Net;
using System.Text;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Colonies;
using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Tests.Industry;

public sealed class RecipeUpdateTests : IDisposable
{
    // Exports since December 2026 key a blueprint by "_key" only.
    private const string Blueprint =
        """{"_key": 681, "activities": {"manufacturing": {"products": [{"typeID": 165, "quantity": 1}], "materials": [{"typeID": 38, "quantity": 90}]}, "copying": {"time": 1}}}""";

    private readonly string _folder = Directory.CreateTempSubdirectory("eic-recipes-").FullName;

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void The_extractor_keeps_manufacturing_and_names_the_build()
    {
        var text = SdeRecipeExtractor.Extract(new MemoryStream(SdeZip(9_999_999)));

        Assert.Equal(9_999_999, SdeRecipeExtractor.BuildOf(text));
        Assert.Equal(new RecipeLine(38, 90), RecipeCatalog.Parse(text).Find(681, IndustryActivity.Manufacturing)!.Materials.Single());
    }

    [Fact]
    public void Older_exports_with_blueprint_type_ids_still_work_and_an_unknown_shape_is_invalid_data()
    {
        var older = Blueprint.Replace("\"_key\"", "\"blueprintTypeID\"", StringComparison.Ordinal);
        var text = SdeRecipeExtractor.Extract(new MemoryStream(SdeZip(9_999_999, older)));

        Assert.NotNull(RecipeCatalog.Parse(text).Find(681, IndustryActivity.Manufacturing));
        Assert.Throws<InvalidDataException>(() => SdeRecipeExtractor.Extract(new MemoryStream(SdeZip(9_999_999, """{"activities": {}}"""))));
    }

    [Fact]
    public async Task The_download_reports_its_progress_up_to_all()
    {
        var build = RecipeCatalog.ShippedBuild + 5;
        var reported = new List<int>();

        await new RecipeUpdater(new HttpClient(new FakeServer(HttpStatusCode.OK, SdeZip(build))), new RecipeLibrary(_folder))
            .DownloadAsync(build, new SynchronousProgress(reported.Add), CancellationToken.None);

        Assert.Equal(100, reported[^1]);
    }

    [Fact]
    public void Without_a_download_the_shipped_recipes_are_used()
    {
        var library = new RecipeLibrary(_folder);

        Assert.True(library.Current.Count > 4_000);
        Assert.Equal(RecipeCatalog.ShippedBuild, library.Build);
    }

    [Fact]
    public void A_newer_download_replaces_the_shipped_recipes()
    {
        WriteDownload(RecipeCatalog.ShippedBuild + 1);
        var library = new RecipeLibrary(_folder);

        Assert.Equal(1, library.Current.Count);
        Assert.Equal(RecipeCatalog.ShippedBuild + 1, library.Build);
    }

    [Fact]
    public void An_older_or_damaged_download_is_ignored()
    {
        WriteDownload(RecipeCatalog.ShippedBuild - 1);
        Assert.Equal(RecipeCatalog.ShippedBuild, Loaded().Build);

        File.WriteAllText(Path.Combine(_folder, RecipeLibrary.FileName), SdeRecipeExtractor.HeaderPrefix + "99999999.\nbroken line\n");
        Assert.Equal(RecipeCatalog.ShippedBuild, Loaded().Build);
    }

    [Fact]
    public async Task A_newer_build_is_offered_and_the_current_one_is_not()
    {
        var newer = RecipeCatalog.ShippedBuild + 5;

        Assert.Equal(newer, await Updater(Latest(newer)).NewerBuildAsync(CancellationToken.None));
        Assert.Null(await Updater(Latest(RecipeCatalog.ShippedBuild)).NewerBuildAsync(CancellationToken.None));
        Assert.Null(await Updater(new FakeServer(HttpStatusCode.ServiceUnavailable, [])).NewerBuildAsync(CancellationToken.None));
    }

    [Fact]
    public async Task The_download_installs_the_recipes_and_removes_the_archive()
    {
        var build = RecipeCatalog.ShippedBuild + 5;
        var server = new FakeServer(HttpStatusCode.OK, SdeZip(build));
        var library = new RecipeLibrary(_folder);

        await new RecipeUpdater(new HttpClient(server), library).DownloadAsync(build, CancellationToken.None);

        Assert.Equal(build, library.Build);
        Assert.Equal(1, library.Current.Count);
        Assert.EndsWith($"eve-online-static-data-{build}-jsonl.zip", server.LastUrl!.AbsoluteUri, StringComparison.Ordinal);
        Assert.Equal([RecipeLibrary.FileName], Directory.GetFiles(_folder).Select(Path.GetFileName));
    }

    [Fact]
    public async Task The_download_also_installs_every_published_item_group()
    {
        var build = Math.Max(RecipeCatalog.ShippedBuild, ItemGroupCatalog.ShippedBuild) + 5;
        var groups = new ItemGroupLibrary(_folder);

        await new RecipeUpdater(new HttpClient(new FakeServer(HttpStatusCode.OK, SdeZip(build))), new RecipeLibrary(_folder), groups)
            .DownloadAsync(build, CancellationToken.None);

        Assert.Equal([new ItemGroup(101, 18, "Mining Drone", "Bergbaudrohne")], groups.Current);
    }

    // One download serves every static data file, so the export is fetched only once.
    [Fact]
    public async Task The_same_download_also_installs_the_planetary_schematics()
    {
        var build = new[] { RecipeCatalog.ShippedBuild, ItemGroupCatalog.ShippedBuild, PlanetSchematicCatalog.ShippedBuild }.Max() + 5;
        var groups = new ItemGroupLibrary(_folder);
        var schematics = new PlanetSchematicLibrary(_folder);
        var server = new FakeServer(HttpStatusCode.OK, SdeZip(build));

        await new RecipeUpdater(new HttpClient(server), new RecipeLibrary(_folder), groups, schematics).DownloadAsync(build, CancellationToken.None);

        var coolant = Assert.Single(schematics.Current.Values);
        Assert.Equal((66, TimeSpan.FromHours(1), new SchematicItem(9832, 5)), (coolant.SchematicId, coolant.CycleTime, coolant.Output));
        Assert.Equal([new SchematicItem(2390, 40), new SchematicItem(3645, 40)], coolant.Inputs);
        Assert.Single(groups.Current);
    }

    [Fact]
    public void The_shipped_schematics_cover_every_factory_recipe_of_the_game()
    {
        var schematics = PlanetSchematicCatalog.Parse(PlanetSchematicCatalog.Shipped);

        Assert.Equal(68, schematics.Count);
        Assert.Equal(new SchematicItem(9832, 5), schematics[66].Output);
        Assert.Equal(PlanetSchematicCatalog.ShippedBuild, RecipeCatalog.ShippedBuild);
    }

    [Fact]
    public async Task A_failed_download_keeps_the_recipes_in_use()
    {
        var library = new RecipeLibrary(_folder);
        var updater = new RecipeUpdater(new HttpClient(new FakeServer(HttpStatusCode.NotFound, [])), library);

        await Assert.ThrowsAsync<HttpRequestException>(() => updater.DownloadAsync(RecipeCatalog.ShippedBuild + 5, CancellationToken.None));

        Assert.Equal(RecipeCatalog.ShippedBuild, library.Build);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    private RecipeLibrary Loaded()
    {
        var library = new RecipeLibrary(_folder);
        library.Reload();

        return library;
    }

    private void WriteDownload(long build)
    {
        File.WriteAllText(Path.Combine(_folder, RecipeLibrary.FileName), SdeRecipeExtractor.Extract(new MemoryStream(SdeZip(build))));
    }

    private RecipeUpdater Updater(FakeServer server)
    {
        return new RecipeUpdater(new HttpClient(server), new RecipeLibrary(_folder));
    }

    private static FakeServer Latest(long build)
    {
        var body = $"{{\"_key\": \"other\", \"value\": 1}}\n{{\"_key\": \"sde\", \"buildNumber\": {build}, \"releaseDate\": \"2026-12-02T11:06:48Z\"}}\n";

        return new FakeServer(HttpStatusCode.OK, Encoding.UTF8.GetBytes(body));
    }

    private static byte[] SdeZip(long build, string blueprint = Blueprint)
    {
        using var buffer = new MemoryStream();

        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(archive, "_sde.jsonl", $"{{\"_key\": \"sde\", \"buildNumber\": {build}}}\n");
            Add(archive, "blueprints.jsonl", blueprint + "\n");
            Add(archive, "categories.jsonl", """{"_key": 11, "published": false}""" + "\n" + """{"_key": 18, "published": true}""" + "\n");
            Add(archive, "groups.jsonl", """{"_key": 101, "categoryID": 18, "name": {"en": "Mining Drone", "de": "Bergbaudrohne"}, "published": true}""" + "\n"
                + """{"_key": 102, "categoryID": 18, "name": {"en": "Old Drone"}, "published": false}""" + "\n"
                + """{"_key": 26, "categoryID": 11, "name": {"en": "Rogue Drone"}, "published": true}""" + "\n");
            Add(archive, "planetSchematics.jsonl", """{"_key": 66, "cycleTime": 3600, "name": {"en": "Coolant"}, "pins": [2470], "types": [{"_key": 2390, "isInput": true, "quantity": 40}, {"_key": 3645, "isInput": true, "quantity": 40}, {"_key": 9832, "isInput": false, "quantity": 5}]}""" + "\n");
        }

        return buffer.ToArray();
    }

    private sealed class SynchronousProgress(Action<int> report) : IProgress<int>
    {
        public void Report(int value)
        {
            report(value);
        }
    }

    private static void Add(ZipArchive archive, string name, string content)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private sealed class FakeServer(HttpStatusCode status, byte[] body) : HttpMessageHandler
    {
        public Uri? LastUrl { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUrl = request.RequestUri;

            return Task.FromResult(new HttpResponseMessage(status) { Content = new ByteArrayContent(body) });
        }
    }
}
