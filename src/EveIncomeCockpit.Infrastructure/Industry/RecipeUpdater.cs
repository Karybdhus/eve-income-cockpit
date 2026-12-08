using System.Text.Json;

using EveIncomeCockpit.Infrastructure.Assets;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Checks CCP's static data for a build newer than the recipes in use and, only when the user agrees, downloads the
/// export (about 100 MB), extracts the recipes into the data folder and removes the download again.
/// </summary>
public sealed class RecipeUpdater(HttpClient http, RecipeLibrary library, ItemGroupLibrary? groups = null)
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

    public Task DownloadAsync(long build, CancellationToken cancellationToken)
    {
        return DownloadAsync(build, null, cancellationToken);
    }

    /// <param name="build">The SDE build to install.</param>
    /// <param name="progress">Receives the downloaded share in percent, when the server tells the size.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    public async Task DownloadAsync(long build, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        var url = new Uri($"https://developers.eveonline.com/static-data/tranquility/eve-online-static-data-{build}-jsonl.zip");
        var folder = Path.GetDirectoryName(library.DownloadedPath)!;
        var zipPath = Path.Combine(folder, "sde-download.zip");
        var tempPath = library.DownloadedPath + ".new";

        try
        {
            await SaveAsync(url, zipPath, progress, cancellationToken).ConfigureAwait(false);

            await using (var zip = File.OpenRead(zipPath))
            {
                await File.WriteAllTextAsync(tempPath, SdeRecipeExtractor.Extract(zip), cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempPath, library.DownloadedPath, overwrite: true);
            library.Reload();
            await SaveGroupsAsync(zipPath, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            File.Delete(zipPath);
            File.Delete(tempPath);
        }
    }

    // The same export carries every item group; an export without them leaves the groups in use as they are.
    private async Task SaveGroupsAsync(string zipPath, CancellationToken cancellationToken)
    {
        if (groups is null)
        {
            return;
        }

        try
        {
            await using var zip = File.OpenRead(zipPath);
            await File.WriteAllTextAsync(groups.DownloadedPath, SdeGroupExtractor.Extract(zip), cancellationToken).ConfigureAwait(false);
            groups.Reload();
        }
        catch (InvalidDataException)
        {
            // Keep the groups in use.
        }
    }

    private async Task SaveAsync(Uri url, string path, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength;
        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using var target = File.Create(path);
        var buffer = new byte[81_920];
        long done = 0;
        var reported = -1;

        while (await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false) is var read and > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            done += read;
            reported = Report(progress, done, total, reported);
        }
    }

    // Only whole new percents are reported, so the notice is not redrawn for every block.
    private static int Report(IProgress<int>? progress, long done, long? total, int reported)
    {
        if (progress is null || total is not > 0)
        {
            return reported;
        }

        var percent = (int)(done * 100 / total.Value);

        if (percent != reported)
        {
            progress.Report(percent);
        }

        return percent;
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
