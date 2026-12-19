using EveIncomeCockpit.App.Updates;

using Velopack;
using Velopack.Sources;

namespace EveIncomeCockpit.Desktop.Updates;

/// <summary>
/// Checks GitHub Releases at startup and downloads a newer version in the background. The user can restart
/// into it at once; otherwise Velopack replaces the installation when the app exits. User data lives outside
/// the installation folder. A development build (not installed through Setup.exe) never updates itself.
/// </summary>
public sealed class VelopackUpdater(bool includeBetas) : IAppUpdater
{
    // Betas are published as GitHub pre-releases; without the user's wish only stable releases are offered.
    private readonly UpdateManager _manager = new(new GithubSource(ReleasePages.RepositoryUrl, accessToken: null, prerelease: includeBetas));

    private VelopackAsset? _downloaded;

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

    public void RestartIntoUpdate()
    {
        if (_downloaded is not null)
        {
            _manager.ApplyUpdatesAndRestart(_downloaded);
        }
    }

    public void ApplyOnExit()
    {
        if (_downloaded is not null)
        {
            _manager.WaitExitThenApplyUpdates(_downloaded, silent: true, restart: false);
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
        _downloaded = update.TargetFullRelease;

        return UpdateResult.ReadyAfterRestart(update.TargetFullRelease.Version.ToString());
    }
}
