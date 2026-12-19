namespace EveIncomeCockpit.App.Updates;

/// <summary>For a start without self-update, such as the designer or the screenshot tool.</summary>
public sealed class NoAppUpdates : IAppUpdater
{
    public Task<UpdateResult> PrepareUpdateAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(UpdateResult.NotInstalled);
    }

    public void RestartIntoUpdate()
    {
    }

    public void ApplyOnExit()
    {
    }
}
