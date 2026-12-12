using System.Text.Json;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Keeps the static data files (recipes, item types and groups, solar systems, schematics, blueprint prices) in step
/// with CCP's static data. It compares the version of every table the files are built from and, only when the user
/// agrees, downloads just the tables that changed, rebuilds the files that depend on them and removes the download.
/// </summary>
public sealed class RecipeUpdater(HttpClient http, RecipeLibrary library, params IReadOnlyList<IStaticDataFile> files)
{
    private const string LatestUrl = "https://sde.evetech.net/tranquility/latest/";

    private static readonly string[] RecipeTables = ["blueprints"];

    private readonly SdeTableVersions _versions = new(Path.GetDirectoryName(library.DownloadedPath)!);

    /// <summary>The build of newer static data, or null when the files are current or the check failed.</summary>
    public async Task<long?> NewerBuildAsync(CancellationToken cancellationToken)
    {
        try
        {
            var release = await LatestAsync(cancellationToken).ConfigureAwait(false);

            return HasNewerData(release) ? release.Build : null;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    public Task<long> DownloadAsync(CancellationToken cancellationToken)
    {
        return DownloadAsync(null, cancellationToken);
    }

    /// <summary>Installs the newest release, which may be later than the one offered, and returns its build.</summary>
    /// <param name="progress">Receives the downloaded share in percent, when the server tells the sizes.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    public async Task<long> DownloadAsync(IProgress<int>? progress, CancellationToken cancellationToken)
    {
        var release = await LatestAsync(cancellationToken).ConfigureAwait(false);
        var installed = _versions.Installed() ?? new Dictionary<string, string>();
        var outdated = Outdated(release, installed);
        var zipPath = Path.Combine(Path.GetDirectoryName(library.DownloadedPath)!, "sde-download.zip");

        try
        {
            // A table the release lacks is left out; the files needing it then stay as they are.
            var tables = outdated.SelectMany(file => file.Tables).Append(SdeRelease.BuildTable).Distinct(StringComparer.Ordinal)
                .Where(release.Tables.ContainsKey)
                .ToDictionary(table => table, table => release.Tables[table].Url);
            await new SdeTableDownload(http).SaveAsync(tables, zipPath, progress, cancellationToken).ConfigureAwait(false);

            var rebuilt = await RebuildAsync(outdated, zipPath, cancellationToken).ConfigureAwait(false);
            _versions.Save(Versions(release, installed, rebuilt, outdated.Except(rebuilt)));

            return release.Build;
        }
        finally
        {
            File.Delete(zipPath);
        }
    }

    private bool HasNewerData(SdeRelease release)
    {
        // The shipped files already hold this release or a later one.
        if (release.Build <= RecipeCatalog.ShippedBuild)
        {
            return false;
        }

        // Before the first table-wise update only the build tells, as the files carry no table versions.
        return _versions.Installed() is { } installed
            ? Outdated(release, installed).Count > 0
            : release.Build > library.Build;
    }

    private List<UpdatedFile> Outdated(SdeRelease release, IReadOnlyDictionary<string, string> installed)
    {
        return AllFiles()
            .Where(file => release.ChangedSince(installed, file.Tables).Count > 0)
            .ToList();
    }

    private IEnumerable<UpdatedFile> AllFiles()
    {
        yield return new UpdatedFile(library.DownloadedPath, RecipeTables, SdeRecipeExtractor.Extract, library.Reload);

        foreach (var file in files)
        {
            yield return new UpdatedFile(file.DownloadedPath, file.Tables, file.Extract, file.Reload);
        }
    }

    // A file the tables no longer fit stays in use as it is, and its tables count as not installed.
    private static async Task<List<UpdatedFile>> RebuildAsync(IEnumerable<UpdatedFile> outdated, string zipPath, CancellationToken cancellationToken)
    {
        var rebuilt = new List<UpdatedFile>();

        foreach (var file in outdated)
        {
            try
            {
                string text;

                await using (var zip = File.OpenRead(zipPath))
                {
                    text = file.Extract(zip);
                }

                var temporary = file.Path + ".new";
                await File.WriteAllTextAsync(temporary, text, cancellationToken).ConfigureAwait(false);
                File.Move(temporary, file.Path, overwrite: true);
                file.Reload();
                rebuilt.Add(file);
            }
            catch (InvalidDataException)
            {
                // Keep the file in use.
            }
        }

        return rebuilt;
    }

    // A table counts as installed only when every file built from it was rebuilt, so a failed file is retried.
    private static Dictionary<string, string> Versions(SdeRelease release, IReadOnlyDictionary<string, string> installed,
        IEnumerable<UpdatedFile> rebuilt, IEnumerable<UpdatedFile> failed)
    {
        var versions = new Dictionary<string, string>(installed, StringComparer.Ordinal);
        var retried = failed.SelectMany(file => file.Tables).ToHashSet(StringComparer.Ordinal);

        foreach (var table in rebuilt.SelectMany(file => file.Tables).Where(table => !retried.Contains(table) && release.Tables.ContainsKey(table)))
        {
            versions[table] = release.Tables[table].Version;
        }

        return versions;
    }

    private async Task<SdeRelease> LatestAsync(CancellationToken cancellationToken)
    {
        var listing = await http.GetStringAsync(new Uri(LatestUrl), cancellationToken).ConfigureAwait(false);

        return SdeRelease.Parse(listing);
    }

    private sealed record UpdatedFile(string Path, IReadOnlyList<string> Tables, Func<Stream, string> Extract, Action Reload);
}
