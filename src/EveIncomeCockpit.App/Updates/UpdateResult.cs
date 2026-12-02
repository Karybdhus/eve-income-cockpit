namespace EveIncomeCockpit.App.Updates;

/// <summary>
/// Outcome of the update check at startup. Only a downloaded update is shown to the user.
/// </summary>
public sealed record UpdateResult(UpdateState State, string? Version = null)
{
    public static UpdateResult NotInstalled { get; } = new(UpdateState.NotInstalled);

    public static UpdateResult UpToDate { get; } = new(UpdateState.UpToDate);

    public static UpdateResult CheckFailed { get; } = new(UpdateState.CheckFailed);

    public static UpdateResult ReadyAfterRestart(string version)
    {
        return new UpdateResult(UpdateState.ReadyAfterRestart, version);
    }
}
