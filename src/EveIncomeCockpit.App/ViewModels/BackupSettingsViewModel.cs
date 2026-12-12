using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// The backups in the settings: list them, take one now, and schedule one to be put back at the next start.
/// The app holds the database open, so it cannot be swapped while running; the user closes and reopens the app.
/// </summary>
public sealed partial class BackupSettingsViewModel : ViewModelBase
{
    private readonly BackupRestore _restore;
    private readonly Func<string> _createBackup;
    private readonly Action _quit;

    [ObservableProperty]
    private IReadOnlyList<BackupRowViewModel> _backups = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPending))]
    private string _pendingText = "";

    [ObservableProperty]
    private string _status = "";

    public BackupSettingsViewModel(BackupRestore restore, Func<string> createBackup, Action quit, string startStatus)
    {
        _restore = restore;
        _createBackup = createBackup;
        _quit = quit;
        _status = startStatus;
        Reload();
    }

    public bool HasPending => PendingText.Length > 0;

    public bool HasBackups => Backups.Count > 0;

    [RelayCommand]
    private void BackupNow()
    {
        try
        {
            _createBackup();
            Status = UiText.BackupCreated;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Status = UiText.BackupFailed;
        }

        Reload();
    }

    [RelayCommand]
    private void CancelRestore()
    {
        _restore.Cancel();
        Reload();
    }

    [RelayCommand]
    private void Quit()
    {
        _quit();
    }

    private void Schedule(BackupFile file)
    {
        _restore.Schedule(file);
        Reload();
    }

    private void Reload()
    {
        Backups = _restore.List().Select(file => new BackupRowViewModel(file, Schedule)).ToList();
        PendingText = _restore.Pending() is { } pending ? UiText.BackupRestorePending(BackupRowViewModel.Describe(pending)) : "";
        OnPropertyChanged(nameof(HasBackups));
    }
}

/// <summary>One backup with its time, reason and size, and the button that schedules it.</summary>
public sealed partial class BackupRowViewModel(BackupFile file, Action<BackupFile> schedule) : ViewModelBase
{
    public string Label => Describe(file);

    public string Size => UiText.Megabytes(file.Bytes);

    public static string Describe(BackupFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        return $"{UiText.DateTime(file.CreatedAt)} · {UiText.BackupReason(file.Reason)}";
    }

    [RelayCommand]
    private void Restore()
    {
        schedule(file);
    }
}
