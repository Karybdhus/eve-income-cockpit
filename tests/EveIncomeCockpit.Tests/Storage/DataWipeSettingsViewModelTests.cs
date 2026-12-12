using EveIncomeCockpit.App;
using EveIncomeCockpit.App.ViewModels;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Tests.Storage;

public sealed class DataWipeSettingsViewModelTests
{
    [Fact]
    public async Task Deleting_asks_first_disconnects_every_character_and_schedules_the_wipe()
    {
        using var database = new TemporaryDatabase();
        var wipe = new DataWipe(database.FilePath);
        var disconnects = 0;
        var settings = new DataWipeSettingsViewModel(wipe, _ =>
        {
            disconnects++;
            return Task.FromResult(false);
        }, () => { });

        settings.AskCommand.Execute(null);
        Assert.True(settings.IsConfirming);
        await settings.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(1, disconnects);
        Assert.True(wipe.IsPending);
        Assert.True(settings.IsPending);
        Assert.Contains(UiText.DataWipeRevokeIncomplete, settings.Status, StringComparison.Ordinal);
    }

    [Fact]
    public void A_scheduled_wipe_can_be_cancelled()
    {
        using var database = new TemporaryDatabase();
        var wipe = new DataWipe(database.FilePath);
        wipe.Schedule();
        var settings = new DataWipeSettingsViewModel(wipe, _ => Task.FromResult(true), () => { });

        settings.CancelWipeCommand.Execute(null);

        Assert.False(wipe.IsPending);
        Assert.True(settings.IsIdle);
    }
}
