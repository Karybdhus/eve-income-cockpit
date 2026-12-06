using System.Text.Json;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Checks CCP's static data for a build newer than the recipes in use and, only when the user agrees, downloads the
/// export (about 100 MB), extracts the recipes into the data folder and removes the download again.
/// </summary>
public sealed class RecipeUpdater(HttpClient http, RecipeLibrary library)
{
    private const string LatestUrl = "https://developers.eveonline.com/static-data/tranquility/latest.jsonl";

    /// <summary>The newer SDE build, or null when the recipes are current or the check failed.</summary>
    public async Task<long?> NewerBuildAsync(CancellationToken cancellationToken)
    {
        try
        {
            var latest = await http.GetStringAsync(new Uri(LatestUrl), cancellationToken).ConfigureAwait(false);
            var build = BuildIn(latest);

            return build > library.Build ? build : null;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    public async Task DownloadAsync(long build, CancellationToken cancellationToken)
    {
        var url = new Uri($"https://developers.eveonline.com/static-data/tranquility/eve-online-static-data-{build}-jsonl.zip");
        var folder = Path.GetDirectoryName(library.DownloadedPath)!;
        var zipPath = Path.Combine(folder, "sde-download.zip");
        var tempPath = library.DownloadedPath + ".new";

        try
        {
            await SaveAsync(url, zipPath, cancellationToken).ConfigureAwait(false);

            await using (var zip = File.OpenRead(zipPath))
            {
                await File.WriteAllTextAsync(tempPath, SdeRecipeExtractor.Extract(zip), cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempPath, library.DownloadedPath, overwrite: true);
            library.Reload();
        }
        finally
        {
            File.Delete(zipPath);
            File.Delete(tempPath);
        }
    }

    private async Task SaveAsync(Uri url, string path, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using var target = File.Create(path);
        await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
    }

    // latest.jsonl lists several records; the one keyed "sde" carries the build number.
    private static long BuildIn(string latest)
    {
        foreach (var line in latest.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            using var document = JsonDocument.Parse(line);

            if (document.RootElement.TryGetProperty("_key", out var key) && key.ValueKind == JsonValueKind.String && key.GetString() == "sde")
            {
                return document.RootElement.GetProperty("buildNumber").GetInt64();
            }
        }

        throw new JsonException("No SDE record in latest.jsonl.");
    }
}
