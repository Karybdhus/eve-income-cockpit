using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// "Delete all data" in the settings: asks once more, revokes every character at CCP and schedules the deletion for
/// the next start, because the running app holds the database open.
/// </summary>
public sealed partial class DataWipeSettingsViewModel : ViewModelBase
{
    private readonly DataWipe _wipe;
    private readonly Func<CancellationToken, Task<bool>> _disconnectAll;
    private readonly Action _quit;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool _isConfirming;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private bool _isWorking;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool _isPending;

    [ObservableProperty]
    private string _status = "";

    public DataWipeSettingsViewModel(DataWipe wipe, Func<CancellationToken, Task<bool>> disconnectAll, Action quit)
    {
        _wipe = wipe;
        _disconnectAll = disconnectAll;
        _quit = quit;
        _isPending = wipe.IsPending;
        _status = _isPending ? UiText.DataWipePending : "";
    }

    public bool IsIdle => !IsConfirming && !IsWorking && !IsPending;

    [RelayCommand]
    private void Ask()
    {
        IsConfirming = true;
    }

    [RelayCommand]
    private void KeepData()
    {
        IsConfirming = false;
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        IsWorking = true;

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var allRevoked = await _disconnectAll(timeout.Token);
        _wipe.Schedule();

        IsWorking = false;
        IsConfirming = false;
        IsPending = true;
        Status = allRevoked ? UiText.DataWipePending : UiText.DataWipePending + " " + UiText.DataWipeRevokeIncomplete;
    }

    private bool CanDelete()
    {
        return !IsWorking;
    }

    [RelayCommand]
    private void CancelWipe()
    {
        _wipe.Cancel();
        IsPending = false;
        Status = UiText.DataWipeCancelled;
    }

    [RelayCommand]
    private void Quit()
    {
        _quit();
    }
}
