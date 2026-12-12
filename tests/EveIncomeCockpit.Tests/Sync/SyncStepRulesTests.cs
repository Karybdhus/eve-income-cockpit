using EveIncomeCockpit.Core.Sync;

namespace EveIncomeCockpit.Tests.Sync;

public sealed class SyncStepRulesTests
{
    [Theory]
    [InlineData(SyncStepStatus.Pending, false, true)]
    [InlineData(SyncStepStatus.Interrupted, false, true)]
    [InlineData(SyncStepStatus.Error, true, true)]
    [InlineData(SyncStepStatus.Error, false, false)]
    [InlineData(SyncStepStatus.Success, false, false)]
    [InlineData(SyncStepStatus.Partial, false, false)]
    [InlineData(SyncStepStatus.ScopeMissing, false, false)]
    [InlineData(SyncStepStatus.AuthorizationMissing, true, false)]
    public void Only_open_or_waiting_steps_are_continued(SyncStepStatus status, bool hasRetryTime, bool expected)
    {
        Assert.Equal(expected, SyncStepRules.IsResumable(status, hasRetryTime));
    }

    [Theory]
    [InlineData(SyncStepStatus.Pending, false, SyncOutcome.Open)]
    [InlineData(SyncStepStatus.Interrupted, false, SyncOutcome.Open)]
    [InlineData(SyncStepStatus.Running, false, SyncOutcome.Running)]
    [InlineData(SyncStepStatus.Success, false, SyncOutcome.Succeeded)]
    [InlineData(SyncStepStatus.Partial, false, SyncOutcome.Succeeded)]
    [InlineData(SyncStepStatus.Error, true, SyncOutcome.Waiting)]
    [InlineData(SyncStepStatus.Error, false, SyncOutcome.Failed)]
    [InlineData(SyncStepStatus.AuthorizationMissing, true, SyncOutcome.Failed)]
    [InlineData(SyncStepStatus.ScopeMissing, false, SyncOutcome.ScopeMissing)]
    public void Every_state_has_one_outcome_for_the_user(SyncStepStatus status, bool hasRetryTime, SyncOutcome expected)
    {
        Assert.Equal(expected, SyncStepRules.Outcome(status, hasRetryTime));
    }

    [Fact]
    public void A_complete_sync_needs_every_step_to_succeed()
    {
        Assert.True(SyncStepRules.IsCompleteSuccess([SyncStepStatus.Success, SyncStepStatus.Success]));
        Assert.False(SyncStepRules.IsCompleteSuccess([SyncStepStatus.Success, SyncStepStatus.Partial]));
        Assert.False(SyncStepRules.IsCompleteSuccess([SyncStepStatus.Success, SyncStepStatus.ScopeMissing]));
        Assert.False(SyncStepRules.IsCompleteSuccess([]));
    }
}
