using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// Says above every page that something went wrong and where the details were written, instead of closing the app.
/// </summary>
public sealed partial class ErrorNoticeViewModel(Action openLogFolder) : ViewModelBase
{
    [ObservableProperty]
    private bool _isVisible;

    public static string Message => UiText.UnexpectedError;

    public void Show()
    {
        IsVisible = true;
    }

    [RelayCommand]
    private void OpenLog()
    {
        openLogFolder();
    }

    [RelayCommand]
    private void Dismiss()
    {
        IsVisible = false;
    }
}
