using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

using EveIncomeCockpit.App.ViewModels;

namespace EveIncomeCockpit.App.Views;

public sealed partial class SettingsPageView : UserControl
{
    public SettingsPageView()
    {
        InitializeComponent();
    }

    // The file dialog belongs to the window, so the view opens it and hands only the chosen paths on.
    private async void OnChooseWalletExports(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsPageViewModel settings || TopLevel.GetTopLevel(this)?.StorageProvider is not { } storage)
        {
            return;
        }

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = true,
            Title = UiText.WalletImport,
            FileTypeFilter = [new FilePickerFileType("CSV, JSON") { Patterns = ["*.csv", "*.json"] }],
        });

        var paths = files.Select(file => file.TryGetLocalPath()).OfType<string>().ToList();

        if (paths.Count > 0)
        {
            settings.ImportWalletExports(paths);
        }
    }
}
