using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// Display settings: language, theme, sidebar style and screen resolution of the current monitor; changes
/// apply immediately through the shell. Also imports wallet exports that reach further back than ESI.
/// </summary>
public sealed partial class SettingsPageViewModel : ViewModelBase
{
    private readonly ShellViewModel _shell;
    private readonly WalletExportImport _walletImport;

    [ObservableProperty]
    private ThemeOptionViewModel _selectedTheme;

    [ObservableProperty]
    private LanguageOptionViewModel _selectedLanguage;

    [ObservableProperty]
    private IReadOnlyList<DisplayOptionViewModel> _displayOptions = [];

    [ObservableProperty]
    private DisplayOptionViewModel? _selectedDisplay;

    [ObservableProperty]
    private string _importStatus = "";

    public SettingsPageViewModel(ShellViewModel shell, WalletExportImport walletImport, JaniceKeySettingsViewModel janice)
    {
        _shell = shell;
        _walletImport = walletImport;
        Janice = janice;
        Themes = ThemeCatalog.All.Select(theme => new ThemeOptionViewModel(theme)).ToList();
        _selectedTheme = Themes.First(option => option.Id == shell.ThemeId);
        Languages = Enum.GetValues<UiLanguage>()
            .Select(language => new LanguageOptionViewModel(language, UiLanguages.DisplayName(language)))
            .ToList();
        _selectedLanguage = Languages.First(option => option.Language == shell.Language);
        RefreshDisplayOptions();
        _shell.PropertyChanged += OnShellChanged;
    }

    public IReadOnlyList<ThemeOptionViewModel> Themes { get; }

    public IReadOnlyList<LanguageOptionViewModel> Languages { get; }

    public ShellViewModel Shell => _shell;

    public JaniceKeySettingsViewModel Janice { get; }

    public string VersionText { get; } = UiText.AppVersion(AppServices.Version);

    /// <summary>Empty unless old data could not be moved because the data folder already held a database.</summary>
    public string LeftoverDatabaseWarning { get; } =
        DatabasePath.LeftoverLegacyDatabase() is { } leftover ? UiText.UnusedDatabase(leftover) : "";

    public bool HasLeftoverDatabase => LeftoverDatabaseWarning.Length > 0;

    /// <summary>Imports the chosen wallet exports one by one; a rejected file does not stop the others.</summary>
    public void ImportWalletExports(IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var lines = new List<string>();

        foreach (var path in paths)
        {
            try
            {
                lines.Add(UiText.WalletImported(_walletImport.Import(path)));
            }
            catch (Exception error) when (error is SyncImportException or IOException or UnauthorizedAccessException)
            {
                lines.Add(UiText.WalletImportFailed(Path.GetFileName(path), error.Message));
            }
        }

        ImportStatus = string.Join(Environment.NewLine, lines);
    }

    partial void OnSelectedThemeChanged(ThemeOptionViewModel value)
    {
        _shell.ThemeId = value.Id;
    }

    partial void OnSelectedLanguageChanged(LanguageOptionViewModel value)
    {
        _shell.Language = value.Language;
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

    // The automatic entry names the resolution Windows reports for this monitor,
    // so the user sees what "automatic" means here.
    private void RefreshDisplayOptions()
    {
        var screen = _shell.CurrentScreen;
        var automaticLabel = $"{UiText.ResolutionAutomatic} ({screen.PhysicalWidth} × {screen.PhysicalHeight})";
        var automatic = new DisplayOptionViewModel(DisplayProfileCatalog.AutomaticId, automaticLabel);
        var profiles = DisplayProfileCatalog.All.Select(profile => new DisplayOptionViewModel(profile.Id, profile.Label));

        DisplayOptions = [automatic, .. profiles];
        SelectedDisplay = DisplayOptions.First(option => option.Id == _shell.DisplayProfileId);
    }
}
