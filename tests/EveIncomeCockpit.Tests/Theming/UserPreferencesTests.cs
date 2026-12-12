using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Theming;

public sealed class UserPreferencesTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly UserPreferences _preferences;

    public UserPreferencesTests()
    {
        var clock = new FixedTimeProvider();
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _preferences = new UserPreferences(new AppSettingsStore(_database.FilePath, clock));
    }

    [Fact]
    public void Defaults_are_following_the_system_theme_and_full_sidebar()
    {
        Assert.Equal("system", _preferences.ThemeId);
        Assert.False(_preferences.CompactSidebar);
    }

    [Fact]
    public void A_chosen_theme_and_sidebar_style_are_remembered()
    {
        _preferences.ThemeId = "minmatar";
        _preferences.CompactSidebar = true;

        Assert.Equal("minmatar", _preferences.ThemeId);
        Assert.True(_preferences.CompactSidebar);
    }

    [Fact]
    public void An_unknown_theme_falls_back_to_the_default()
    {
        _preferences.ThemeId = "high-contrast";

        Assert.Equal("system", _preferences.ThemeId);
    }

    [Fact]
    public void The_window_placement_is_remembered_and_absent_before_the_first_close()
    {
        Assert.Null(_preferences.WindowPlacement);

        _preferences.WindowPlacement = new WindowPlacement(40, 60, 1600, 900, Maximized: true);

        Assert.Equal(new WindowPlacement(40, 60, 1600, 900, Maximized: true), _preferences.WindowPlacement);
    }

    [Fact]
    public void A_chosen_language_is_remembered()
    {
        _preferences.Language = UiLanguage.English;

        Assert.Equal(UiLanguage.English, _preferences.Language);
    }

    public void Dispose()
    {
        _database.Dispose();
    }
}
