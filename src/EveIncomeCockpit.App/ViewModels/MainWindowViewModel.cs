using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.App.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly AppServices? _services;
    private CancellationTokenSource? _login;

    [ObservableProperty]
    private string _statusMessage = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConnectCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelLoginCommand))]
    private bool _isLoggingIn;

    public MainWindowViewModel(AppServices services)
    {
        _services = services;
        ReloadCharacters();
    }

    /// <summary>Startup stopped before any service could run, e.g. a database from a newer version.</summary>
    public MainWindowViewModel(string startupError)
    {
        StartupError = startupError;
    }

    public string Title { get; } = UiText.AppTitle;

    public string? StartupError { get; }

    public bool IsReady => StartupError is null;

    public ObservableCollection<CharacterRowViewModel> Characters { get; } = [];

    public bool HasNoCharacters => IsReady && Characters.Count == 0;

    [RelayCommand(CanExecute = nameof(CanConnect))]
    private async Task ConnectAsync()
    {
        _login = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        IsLoggingIn = true;
        StatusMessage = UiText.WaitingForBrowser;

        try
        {
            var character = await _services!.Login.ConnectAsync(_login.Token);
            StatusMessage = UiText.LoginSucceeded(character.Name);
        }
        catch (OperationCanceledException)
        {
            StatusMessage = UiText.LoginCancelled;
        }
        catch (Exception error) when (error is SsoException or HttpRequestException)
        {
            StatusMessage = UiText.LoginFailed(error.Message);
        }
        finally
        {
            FinishLogin();
        }
    }

    private bool CanConnect()
    {
        return IsReady && !IsLoggingIn;
    }

    [RelayCommand(CanExecute = nameof(IsLoggingIn))]
    private void CancelLogin()
    {
        _login?.Cancel();
    }

    [RelayCommand]
    private void Disconnect(CharacterRowViewModel character)
    {
        _services!.Characters.Disconnect(character.CharacterId);
        ReloadCharacters();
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
        Characters.Clear();

        foreach (var record in _services!.Characters.List())
        {
            Characters.Add(new CharacterRowViewModel(record));
        }

        OnPropertyChanged(nameof(HasNoCharacters));
    }

    public void Dispose()
    {
        _login?.Dispose();
        _login = null;
    }
}
