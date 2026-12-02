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
    public void Defaults_are_cockpit_theme_full_sidebar_and_automatic_resolution()
    {
        Assert.Equal("cockpit", _preferences.ThemeId);
        Assert.False(_preferences.CompactSidebar);
        Assert.Equal("auto", _preferences.DisplayProfileFor("any-screen"));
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

        Assert.Equal("cockpit", _preferences.ThemeId);
    }

    [Fact]
    public void A_chosen_language_is_remembered()
    {
        _preferences.Language = UiLanguage.English;

        Assert.Equal(UiLanguage.English, _preferences.Language);
    }

    [Fact]
    public void Resolution_is_kept_per_monitor()
    {
        _preferences.SetDisplayProfile(@"\.\DISPLAY1", "3840x2160");
        _preferences.SetDisplayProfile(@"\.\DISPLAY2", "1920x1080");

        Assert.Equal("3840x2160", _preferences.DisplayProfileFor(@"\.\DISPLAY1"));
        Assert.Equal("1920x1080", _preferences.DisplayProfileFor(@"\.\DISPLAY2"));
    }

    [Fact]
    public void An_unknown_resolution_falls_back_to_automatic()
    {
        _preferences.SetDisplayProfile("screen", "1024x768");

        Assert.Equal("auto", _preferences.DisplayProfileFor("screen"));
    }

    public void Dispose()
    {
        _database.Dispose();
    }
}
