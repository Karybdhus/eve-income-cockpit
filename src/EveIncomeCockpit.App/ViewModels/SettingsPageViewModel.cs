using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// Display settings: theme, sidebar style and screen resolution of the current monitor.
/// Changes apply immediately through the shell.
/// </summary>
public sealed partial class SettingsPageViewModel : ViewModelBase
{
    private readonly ShellViewModel _shell;

    [ObservableProperty]
    private ThemeOptionViewModel _selectedTheme;

    [ObservableProperty]
    private IReadOnlyList<DisplayOptionViewModel> _displayOptions = [];

    [ObservableProperty]
    private DisplayOptionViewModel? _selectedDisplay;

    public SettingsPageViewModel(ShellViewModel shell)
    {
        _shell = shell;
        Themes = ThemeCatalog.All.Select(theme => new ThemeOptionViewModel(theme)).ToList();
        _selectedTheme = Themes.First(option => option.Id == shell.ThemeId);
        RefreshDisplayOptions();
        _shell.PropertyChanged += OnShellChanged;
    }

    public IReadOnlyList<ThemeOptionViewModel> Themes { get; }

    public ShellViewModel Shell => _shell;

    partial void OnSelectedThemeChanged(ThemeOptionViewModel value)
    {
        _shell.ThemeId = value.Id;
    }

    partial void OnSelectedDisplayChanged(DisplayOptionViewModel? value)
    {
        if (value is not null && value.Id != _shell.DisplayProfileId)
        {
            _shell.DisplayProfileId = value.Id;
        }
    }

    private void OnShellChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShellViewModel.CurrentScreen))
        {
            RefreshDisplayOptions();
        }
    }

    // The automatic entry names the detected resolution, so the user sees what "automatic" means here.
    private void RefreshDisplayOptions()
    {
        var screen = _shell.CurrentScreen;
        var detected = DisplayProfileCatalog.Closest(screen.PhysicalWidth, screen.PhysicalHeight);
        var automaticLabel = $"{UiText.ResolutionAutomatic} ({detected.Label})";
        var automatic = new DisplayOptionViewModel(DisplayProfileCatalog.AutomaticId, automaticLabel);
        var profiles = DisplayProfileCatalog.All.Select(profile => new DisplayOptionViewModel(profile.Id, profile.Label));

        DisplayOptions = [automatic, .. profiles];
        SelectedDisplay = DisplayOptions.First(option => option.Id == _shell.DisplayProfileId);
    }
}
