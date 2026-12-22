using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// "Copy real data" in the settings of the test app: schedules a fresh copy of the installed app's data for the next
/// start, because the running app holds its database open.
/// </summary>
public sealed partial class RealDataSettingsViewModel : ViewModelBase
{
    private readonly RealDataCopy _realData;
    private readonly Action _quit;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCopy))]
    private bool _isPending;

    [ObservableProperty]
    private string _status;

    public RealDataSettingsViewModel(RealDataCopy realData, Action quit, string startStatus)
    {
        _realData = realData;
        _quit = quit;
        _isPending = realData.IsPending;
        _status = StatusFor(realData, startStatus);
    }

    public bool CanCopy => !IsPending && _realData.SourceExists;

    [RelayCommand]
    private void Copy()
    {
        _realData.Schedule();
        IsPending = true;
        Status = UiText.RealDataPending;
    }

    [RelayCommand]
    private void CancelCopy()
    {
        _realData.Cancel();
        IsPending = false;
        Status = "";
    }

    [RelayCommand]
    private void Quit()
    {
        _quit();
    }

    private static string StatusFor(RealDataCopy realData, string startStatus)
    {
        if (realData.IsPending)
        {
            return UiText.RealDataPending;
        }

        return realData.SourceExists ? startStatus : UiText.RealDataMissing;
    }
}
