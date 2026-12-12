using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// Offers newer static data (recipes, item names and groups, systems, schematics) above every page. Nothing is
/// downloaded until the user agrees, because the changed tables can reach about 30 MB. The message is read from the state each time, so it follows a language change.
/// </summary>
public sealed partial class RecipeUpdateNoticeViewModel(Func<IProgress<int>, CancellationToken, Task<long>> download) : ViewModelBase
{
    private long _build;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Message))]
    private int? _percent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Message), nameof(IsVisible), nameof(CanDownload), nameof(CanDismiss))]
    private RecipeUpdateState _state = RecipeUpdateState.Hidden;

    public bool IsVisible => State != RecipeUpdateState.Hidden;

    public bool CanDownload => State is RecipeUpdateState.Offered or RecipeUpdateState.Failed;

    public bool CanDismiss => State is RecipeUpdateState.Offered or RecipeUpdateState.Done or RecipeUpdateState.Failed;

    public string Message => State switch
    {
        RecipeUpdateState.Offered => UiText.RecipeUpdateOffered(_build),
        RecipeUpdateState.Downloading => UiText.RecipeUpdateDownloading(Percent),
        RecipeUpdateState.Done => UiText.RecipeUpdateDone(_build),
        RecipeUpdateState.Failed => UiText.RecipeUpdateFailed,
        _ => "",
    };

    public void Offer(long build)
    {
        _build = build;
        State = RecipeUpdateState.Offered;
    }

    [RelayCommand]
    private async Task DownloadAsync()
    {
        Percent = null;
        State = RecipeUpdateState.Downloading;

        try
        {
            _build = await download(new Progress<int>(percent => Percent = percent), CancellationToken.None);
            State = RecipeUpdateState.Done;
        }
        catch (Exception error) when (error is HttpRequestException or IOException or InvalidDataException or TaskCanceledException or UnauthorizedAccessException)
        {
            State = RecipeUpdateState.Failed;
        }
    }

    [RelayCommand]
    private void Dismiss()
    {
        State = RecipeUpdateState.Hidden;
    }
}
