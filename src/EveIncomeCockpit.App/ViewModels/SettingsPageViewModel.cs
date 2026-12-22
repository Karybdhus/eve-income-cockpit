using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Diagnostics;
using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.Infrastructure.Editions;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// Display settings: language, theme and sidebar style; the operating system's scaling sizes the app. Changes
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
    private string _importStatus = "";

    public DataWipeSettingsViewModel? Wipe { get; init; }

    /// <summary>Null in the released app, which has no other app to copy data from.</summary>
    public RealDataSettingsViewModel? RealData { get; init; }

    public bool HasRealData => RealData is not null;

    /// <summary>Null in the released app, which updates itself from the published releases.</summary>
    public TestBuildSettingsViewModel? TestBuild { get; init; }

    public bool HasTestBuild => TestBuild is not null;

    /// <summary>The test app takes local builds only, so it offers no beta updates.</summary>
    public bool UpdatesItself { get; } = !AppEdition.Current.IsTest;

    public SettingsPageViewModel(ShellViewModel shell, WalletExportImport walletImport, JaniceKeySettingsViewModel janice, BackupSettingsViewModel backups)
    {
        Backups = backups;
        _shell = shell;
        _walletImport = walletImport;
        Janice = janice;
        Themes = [ThemeOptionViewModel.FollowSystem(), .. ThemeCatalog.All.Select(theme => new ThemeOptionViewModel(theme))];
        _selectedTheme = Themes.First(option => option.Id == shell.ThemeId);
        Languages = Enum.GetValues<UiLanguage>()
            .Select(language => new LanguageOptionViewModel(language, UiLanguages.DisplayName(language)))
            .ToList();
        _selectedLanguage = Languages.First(option => option.Language == shell.Language);
    }

    public IReadOnlyList<ThemeOptionViewModel> Themes { get; }

    public IReadOnlyList<LanguageOptionViewModel> Languages { get; }

    public ShellViewModel Shell => _shell;

    public JaniceKeySettingsViewModel Janice { get; }

    public BackupSettingsViewModel Backups { get; }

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

    [RelayCommand]
    private static void OpenErrorLog()
    {
        ErrorReporting.OpenLogFolder();
    }

    partial void OnSelectedThemeChanged(ThemeOptionViewModel value)
    {
        _shell.ThemeId = value.Id;
    }

    partial void OnSelectedLanguageChanged(LanguageOptionViewModel value)
    {
        _shell.Language = value.Language;
    }
}
