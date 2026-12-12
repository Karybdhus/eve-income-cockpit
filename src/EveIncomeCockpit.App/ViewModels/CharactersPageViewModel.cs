using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// Connect characters, select their modules, grant the matching permissions.
/// </summary>
public sealed partial class CharactersPageViewModel : ViewModelBase, IRefreshOnShow, IDisposable
{
    private readonly AppServices _services;
    private CancellationTokenSource? _login;

    [ObservableProperty]
    private string _statusMessage = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConnectCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelLoginCommand))]
    [NotifyCanExecuteChangedFor(nameof(ToggleModuleCommand))]
    [NotifyCanExecuteChangedFor(nameof(GrantPermissionsCommand))]
    private bool _isLoggingIn;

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

    [RelayCommand]
    private void ToggleTrader(CharacterRowViewModel character)
    {
        _services.Traders.Set(long.Parse(character.CharacterId, CultureInfo.InvariantCulture), !character.IsTrader);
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
    private async Task DisconnectAsync(CharacterRowViewModel character)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var revoked = await _services.SignOut.DisconnectAsync(character.CharacterId, timeout.Token);

        StatusMessage = revoked ? UiText.DisconnectedAtCcp(character.Name) : UiText.DisconnectedLocallyOnly(character.Name);
        ReloadCharacters();
    }

    public void Refresh()
    {
        ReloadCharacters();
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
        var traders = _services.Traders.All();
        Characters.Clear();

        foreach (var record in _services.Characters.List())
        {
            var lastSync = _services.SyncRuns.LastCompleteSync(record.CharacterId);
            Characters.Add(new CharacterRowViewModel(record, lastSync, traders.Contains(long.Parse(record.CharacterId, CultureInfo.InvariantCulture))));
        }

        OnPropertyChanged(nameof(HasNoCharacters));
    }

    public void Dispose()
    {
        _login?.Dispose();
        _login = null;
    }
}
