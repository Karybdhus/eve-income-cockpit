using Velopack;
using Velopack.Sources;

namespace EveIncomeCockpit.App.Updates;

/// <summary>
/// Checks GitHub Releases at startup and downloads a newer version in the background. The user can restart
/// into it at once; otherwise Velopack replaces the installation when the app exits. User data lives outside
/// the installation folder. A development build (not installed through Setup.exe) never updates itself.
/// </summary>
public sealed class AppUpdater(bool includeBetas)
{
    public const string RepositoryUrl = "https://github.com/Karybdhus/eve-income-cockpit";

    // Betas are published as GitHub pre-releases; without the user's wish only stable releases are offered.
    private readonly UpdateManager _manager = new(new GithubSource(RepositoryUrl, accessToken: null, prerelease: includeBetas));

    private VelopackAsset? _downloaded;

    public static string ReleaseNotesUrl(string version)
    {
        return $"{RepositoryUrl}/releases/tag/v{version}";
    }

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

    /// <summary>Starts the downloaded version now; the current process ends.</summary>
    public void RestartIntoUpdate()
    {
        if (_downloaded is not null)
        {
            _manager.ApplyUpdatesAndRestart(_downloaded);
        }
    }

    /// <summary>Called on exit: the downloaded version replaces the installation without restarting it.</summary>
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
