using System.Text.Json;

namespace EveIncomeCockpit.App.Updates;

/// <summary>
/// Brings the static game data (recipes, item names and groups, systems, schematics) up to CCP's newest release at the
/// start of every sync, before ESI is asked, so a sync never reads new items against old names. It runs without a
/// question (user, 2026-12-13): only the changed tables are fetched, usually a few MB. A failure keeps the data in use
/// and does not stop the sync; it is logged and tried again with the next sync.
/// </summary>
public sealed class StaticDataRefresh(
    Func<CancellationToken, Task<long?>> newerBuild,
    Func<IProgress<int>?, CancellationToken, Task<long>> download,
    Action dataChanged,
    Action<Exception> log)
{
    /// <summary>True when newer data was installed.</summary>
    public async Task<bool> RunAsync(IProgress<int>? progress, CancellationToken cancellationToken)
    {
        try
        {
            if (await newerBuild(cancellationToken) is null)
            {
                return false;
            }

            await download(progress, cancellationToken);
            dataChanged();

            return true;
        }
        catch (Exception error) when (error is HttpRequestException or IOException or InvalidDataException or JsonException or TaskCanceledException or UnauthorizedAccessException)
        {
            log(error);

            return false;
        }
    }
}
