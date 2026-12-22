using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Updates;
using EveIncomeCockpit.App.ViewModels;

namespace EveIncomeCockpit.Tests.Updates;

public sealed class TestBuildSettingsViewModelTests
{
    [Fact]
    public async Task Nothing_is_updated_until_the_button_is_pressed()
    {
        var updates = 0;
        var settings = new TestBuildSettingsViewModel(() =>
        {
            updates++;
            return Task.FromResult(UpdateResult.UpToDate);
        });

        Assert.Equal(0, updates);
        Assert.Empty(settings.Status);

        await settings.UpdateCommand.ExecuteAsync(null);

        Assert.Equal(1, updates);
        Assert.Equal(UiText.TestBuildUpToDate, settings.Status);
    }

    [Fact]
    public async Task Every_outcome_is_explained()
    {
        Assert.Equal(UiText.TestBuildFailed, await StatusAfter(UpdateResult.CheckFailed));
        Assert.Equal(UiText.TestBuildNotAvailable, await StatusAfter(UpdateResult.NotInstalled));
        Assert.Equal(UiText.TestBuildRestarting, await StatusAfter(UpdateResult.ReadyAfterRestart("1.0.1-local.1")));
    }

    private static async Task<string> StatusAfter(UpdateResult result)
    {
        var settings = new TestBuildSettingsViewModel(() => Task.FromResult(result));
        await settings.UpdateCommand.ExecuteAsync(null);

        return settings.Status;
    }
}
