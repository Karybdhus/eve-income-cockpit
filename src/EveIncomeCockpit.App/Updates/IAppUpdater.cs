namespace EveIncomeCockpit.App.Updates;

/// <summary>
/// Self-update of an installed app. Only the desktop start provides one; elsewhere the store or the user installs
/// new versions.
/// </summary>
public interface IAppUpdater
{
    Task<UpdateResult> PrepareUpdateAsync(CancellationToken cancellationToken);

    /// <summary>Starts the downloaded version now; the current process ends.</summary>
    void RestartIntoUpdate();

    /// <summary>Called on exit: the downloaded version replaces the installation without restarting it.</summary>
    void ApplyOnExit();
}
