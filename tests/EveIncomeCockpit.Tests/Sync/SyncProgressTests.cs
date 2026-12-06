using EveIncomeCockpit.Core.Sync;

namespace EveIncomeCockpit.Tests.Sync;

public sealed class SyncProgressTests
{
    [Fact]
    public void Every_step_is_counted_once_and_waiting_steps_count_as_done()
    {
        var progress = SyncProgress.Of(
        [
            (SyncStepStatus.Success, false),
            (SyncStepStatus.Partial, false),
            (SyncStepStatus.Error, true),
            (SyncStepStatus.Error, false),
            (SyncStepStatus.AuthorizationMissing, false),
            (SyncStepStatus.ScopeMissing, false),
            (SyncStepStatus.Running, false),
            (SyncStepStatus.Pending, false),
            (SyncStepStatus.Interrupted, false),
        ]);

        Assert.Equal(new SyncProgress(9, 2, 1, 2, 2, 1, 1), progress);
        Assert.Equal(6, progress.Done);
    }
}
