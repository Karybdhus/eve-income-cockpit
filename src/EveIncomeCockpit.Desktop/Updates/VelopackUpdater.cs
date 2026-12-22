using EveIncomeCockpit.App.Updates;

using Velopack;
using Velopack.Sources;

namespace EveIncomeCockpit.Desktop.Updates;

/// <summary>
/// Finds and downloads a newer version: the released app on GitHub Releases at startup, the test app in the folder of
/// local test builds when the user asks for it. The user can restart
/// into it at once; otherwise Velopack replaces the installation when the app exits. User data lives outside
/// the installation folder. A development build (not installed through Setup.exe) never updates itself.
/// </summary>
public sealed class VelopackUpdater(IUpdateSource source) : IAppUpdater
{
    private readonly UpdateManager _manager = new(source);

    private VelopackAsset? _downloaded;

    // Betas are published as GitHub pre-releases; without the user's wish only stable releases are offered.
    public static VelopackUpdater FromPublishedReleases(bool includeBetas)
    {
        return new VelopackUpdater(new GithubSource(ReleasePages.RepositoryUrl, accessToken: null, prerelease: includeBetas));
    }

    public static VelopackUpdater FromFolder(string folder)
    {
        return new VelopackUpdater(new SimpleFileSource(new DirectoryInfo(folder)));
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
