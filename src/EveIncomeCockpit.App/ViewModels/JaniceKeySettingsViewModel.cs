using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.Infrastructure.Buyback;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>Enters or removes the user's Janice key. The stored key is never shown again, only whether one exists.</summary>
public sealed partial class JaniceKeySettingsViewModel(JaniceKeyStore keys) : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _keyText = "";

    [ObservableProperty]
    private string _status = keys.HasKey ? UiText.JaniceKeyStored : UiText.JaniceKeyMissing;

    private bool CanSave => KeyText.Trim().Length > 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        keys.Save(KeyText);
        KeyText = "";
        Status = UiText.JaniceKeyStored;
    }

    [RelayCommand]
    private void Remove()
    {
        keys.Remove();
        Status = UiText.JaniceKeyMissing;
    }
}
