using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Updates;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// "Update" in the settings of the test app: fetches the newest local test build and restarts into it. Nothing happens
/// without the button; <paramref name="update"/> only returns when there was nothing to restart into.
/// </summary>
public sealed partial class TestBuildSettingsViewModel(Func<Task<UpdateResult>> update) : ViewModelBase
{
    [ObservableProperty]
    private string _status = "";

    [RelayCommand]
    private async Task UpdateAsync()
    {
        Status = UiText.TestBuildUpdating;

        var result = await update();

        Status = result.State switch
        {
            UpdateState.ReadyAfterRestart => UiText.TestBuildRestarting,
            UpdateState.UpToDate => UiText.TestBuildUpToDate,
            UpdateState.CheckFailed => UiText.TestBuildFailed,
            _ => UiText.TestBuildNotAvailable,
        };
    }
}
