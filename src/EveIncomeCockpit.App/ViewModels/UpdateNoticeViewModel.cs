using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Updates;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// The update notice above every page and on the startup error screen: a downloaded version with a
/// restart button, a finished update with a link to its release notes, or the result of the check.
/// </summary>
public sealed partial class UpdateNoticeViewModel(Action restartIntoUpdate) : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible))]
    private string _message = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReleaseNotes))]
    private Uri? _releaseNotesUrl;

    [ObservableProperty]
    private bool _canRestart;

    [ObservableProperty]
    private bool _canDismiss;

    public bool IsVisible => Message.Length > 0;

    public bool HasReleaseNotes => ReleaseNotesUrl is not null;

    public void ShowChecking()
    {
        Show(UiText.UpdateChecking, version: null, canRestart: false, canDismiss: false);
    }

    /// <summary>
    /// Shows a downloaded version. Where the app cannot be used, every outcome is shown, so the user
    /// knows whether waiting helps; otherwise "up to date" and failures stay silent.
    /// </summary>
    public void ShowResult(UpdateResult result, bool reportEveryOutcome)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result is { State: UpdateState.ReadyAfterRestart, Version: { } version })
        {
            Show(UiText.UpdateReady(version), version, canRestart: true, canDismiss: false);
            return;
        }

        var outcome = result.State switch
        {
            UpdateState.UpToDate when reportEveryOutcome => UiText.UpdateNothingNewer,
            UpdateState.CheckFailed when reportEveryOutcome => UiText.UpdateCheckFailed,
            _ => "",
        };
        Show(outcome, version: null, canRestart: false, canDismiss: false);
    }

    public void ShowInstalled(string version)
    {
        Show(UiText.UpdateInstalled(version), version, canRestart: false, canDismiss: true);
    }

    [RelayCommand]
    private void Restart()
    {
        restartIntoUpdate();
    }

    [RelayCommand]
    private void Dismiss()
    {
        Show("", version: null, canRestart: false, canDismiss: false);
    }

    private void Show(string message, string? version, bool canRestart, bool canDismiss)
    {
        Message = message;
        ReleaseNotesUrl = version is null ? null : new Uri(AppUpdater.ReleaseNotesUrl(version));
        CanRestart = canRestart;
        CanDismiss = canDismiss;
    }
}
