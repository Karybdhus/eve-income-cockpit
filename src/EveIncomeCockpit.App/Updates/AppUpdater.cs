using Velopack;
using Velopack.Sources;

namespace EveIncomeCockpit.App.Updates;

/// <summary>
/// Checks GitHub Releases at startup, downloads a newer version in the background and lets Velopack
/// replace the installation once the app exits. User data lives outside the installation folder.
/// A development build (not installed through Setup.exe) never updates itself.
/// </summary>
public sealed class AppUpdater
{
    public const string RepositoryUrl = "https://github.com/Karybdhus/eve-income-cockpit";

    // Test builds are published as pre-releases, so testers receive them too.
    private readonly UpdateManager _manager = new(new GithubSource(RepositoryUrl, accessToken: null, prerelease: true));

    public async Task<UpdateResult> PrepareUpdateAsync(CancellationToken cancellationToken)
    {
        if (!_manager.IsInstalled)
        {
            return UpdateResult.NotInstalled;
        }

        try
        {
            return await DownloadNewerVersionAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (error is HttpRequestException or IOException or InvalidOperationException
                                          or OperationCanceledException)
        {
            // No connection or GitHub unavailable: the app keeps working, the next start tries again.
            return UpdateResult.CheckFailed;
        }
    }

    private async Task<UpdateResult> DownloadNewerVersionAsync(CancellationToken cancellationToken)
    {
        var update = await _manager.CheckForUpdatesAsync().ConfigureAwait(false);

        if (update is null)
        {
            return UpdateResult.UpToDate;
        }

        await _manager.DownloadUpdatesAsync(update, progress: null, cancellationToken).ConfigureAwait(false);
        _manager.WaitExitThenApplyUpdates(update.TargetFullRelease, silent: true, restart: false);

        return UpdateResult.ReadyAfterRestart(update.TargetFullRelease.Version.ToString());
    }
}
