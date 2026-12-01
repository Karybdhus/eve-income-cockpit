using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.Infrastructure.Settings;

namespace EveIncomeCockpit.App.Preferences;

/// <summary>
/// The user's display preferences, read from and written to the local settings store.
/// The resolution profile is kept per monitor, because a 4K screen and a laptop screen need different sizes.
/// </summary>
public sealed class UserPreferences(AppSettingsStore store)
{
    private const string ThemeKey = "ui.theme";
    private const string CompactSidebarKey = "ui.sidebar.compact";
    private const string DisplayKeyPrefix = "ui.display.";

    public string ThemeId
    {
        get => ThemeCatalog.Contains(store.Get(ThemeKey)) ? store.Get(ThemeKey)! : ThemeCatalog.DefaultId;
        set => store.Set(ThemeKey, ThemeCatalog.Contains(value) ? value : ThemeCatalog.DefaultId);
    }

    public bool CompactSidebar
    {
        get => store.Get(CompactSidebarKey) == "true";
        set => store.Set(CompactSidebarKey, value ? "true" : "false");
    }

    /// <summary>The chosen resolution profile id for a monitor, or <see cref="DisplayProfileCatalog.AutomaticId"/>.</summary>
    public string DisplayProfileFor(string screenKey)
    {
        var stored = store.Get(DisplayKeyPrefix + screenKey);

        return DisplayProfileCatalog.Find(stored) is null ? DisplayProfileCatalog.AutomaticId : stored!;
    }

    public void SetDisplayProfile(string screenKey, string profileId)
    {
        var known = DisplayProfileCatalog.Find(profileId) is not null;
        store.Set(DisplayKeyPrefix + screenKey, known ? profileId : DisplayProfileCatalog.AutomaticId);
    }
}
