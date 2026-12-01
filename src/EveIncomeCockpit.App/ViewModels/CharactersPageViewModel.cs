using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// Connect characters, select their modules, grant the matching permissions and start a manual sync.
/// </summary>
public sealed partial class CharactersPageViewModel : ViewModelBase, IDisposable
{
    private readonly AppServices _services;
    private CancellationTokenSource? _login;

    [ObservableProperty]
    private string _statusMessage = "";

    [ObservableProperty]
    private string _syncMessage = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConnectCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelLoginCommand))]
    [NotifyCanExecuteChangedFor(nameof(ToggleModuleCommand))]
    [NotifyCanExecuteChangedFor(nameof(GrantPermissionsCommand))]
    private bool _isLoggingIn;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncNowCommand))]
    private bool _isSyncing;

    public CharactersPageViewModel(AppServices services)
    {
        _services = services;
        ReloadCharacters();
    }

    public ObservableCollection<CharacterRowViewModel> Characters { get; } = [];

    public bool HasNoCharacters => Characters.Count == 0;

    [RelayCommand(CanExecute = nameof(CanStartLogin))]
    private Task ConnectAsync()
    {
        return RunLoginAsync(async token =>
        {
            var character = await _services.Login.ConnectAsync(token);
            StatusMessage = UiText.LoginSucceeded(character.Name);
        });
    }

    /// <summary>Selecting or deselecting a module is local; no login happens here.</summary>
    [RelayCommand(CanExecute = nameof(CanStartLogin))]
    private void ToggleModule(ModuleToggleViewModel toggle)
    {
        if (toggle.IsSelected)
        {
            _services.Modules.Disable(toggle.CharacterId, toggle.Module);
        }
        else
        {
            _services.Modules.Enable(toggle.CharacterId, toggle.Module);
        }

        ReloadCharacters();
    }

    [RelayCommand(CanExecute = nameof(CanStartLogin))]
    private Task GrantPermissionsAsync(CharacterRowViewModel character)
    {
        return RunLoginAsync(async token =>
        {
            var granted = await _services.Login.GrantSelectedModulesAsync(character.CharacterId, token);
            StatusMessage = UiText.LoginSucceeded(granted.Name);
        });
    }

    private bool CanStartLogin()
    {
        return !IsLoggingIn;
    }

    [RelayCommand(CanExecute = nameof(IsLoggingIn))]
    private void CancelLogin()
    {
        _login?.Cancel();
    }

    [RelayCommand]
    private void Disconnect(CharacterRowViewModel character)
    {
        _services.Characters.Disconnect(character.CharacterId);
        ReloadCharacters();
    }

    [RelayCommand(CanExecute = nameof(CanSync))]
    private async Task SyncNowAsync()
    {
        IsSyncing = true;
        SyncMessage = UiText.SyncRunning;

        try
        {
            var runId = await _services.Sync.RunAsync(CancellationToken.None);
            SyncMessage = DescribeRun(_services.SyncRuns.Steps(runId));
        }
        finally
        {
            IsSyncing = false;
            ReloadCharacters();
        }
    }

    private bool CanSync()
    {
        return !IsSyncing;
    }

    private static string DescribeRun(IReadOnlyList<SyncStep> steps)
    {
        if (steps.Count == 0)
        {
            return UiText.SyncNothingToDo;
        }

        var succeeded = steps.Count(step => step.Status is SyncStepStatus.Success or SyncStepStatus.Partial);
        var waiting = steps.Where(step => step.IsResumable).ToList();
        var failed = steps.Count - succeeded - waiting.Count;

        return UiText.SyncSummary(succeeded, failed, waiting.Count, waiting.Min(step => step.RetryAt));
    }

    private async Task RunLoginAsync(Func<CancellationToken, Task> login)
    {
        _login = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        IsLoggingIn = true;
        StatusMessage = UiText.WaitingForBrowser;

        try
        {
            await login(_login.Token);
        }
        catch (OperationCanceledException)
        {
            StatusMessage = UiText.LoginCancelled;
        }
        catch (Exception error) when (error is SsoException or HttpRequestException or EsiException)
        {
            StatusMessage = UiText.LoginFailed(error.Message);
        }
        finally
        {
            FinishLogin();
        }
    }

    private void FinishLogin()
    {
        IsLoggingIn = false;
        _login?.Dispose();
        _login = null;
        ReloadCharacters();
    }

    private void ReloadCharacters()
    {
        var available = SyncSourceCatalog.AvailableModules(SyncSourceCatalog.All);
        Characters.Clear();

        foreach (var record in _services.Characters.List())
        {
            var lastSync = _services.SyncRuns.LastCompleteSync(record.CharacterId);
            Characters.Add(new CharacterRowViewModel(record, available, lastSync));
        }

        OnPropertyChanged(nameof(HasNoCharacters));
    }

    public void Dispose()
    {
        _login?.Dispose();
        _login = null;
    }
}
