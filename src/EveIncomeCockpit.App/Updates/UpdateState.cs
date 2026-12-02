namespace EveIncomeCockpit.App.Updates;

/// <summary>
/// The states of the startup update check.
/// </summary>
public enum UpdateState
{
    NotInstalled,
    UpToDate,
    CheckFailed,
    ReadyAfterRestart,
}
