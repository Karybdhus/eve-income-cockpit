using System.Globalization;

using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Settings;

namespace EveIncomeCockpit.App.Preferences;

/// <summary>
/// The user's display preferences, read from and written to the local settings store.
/// The resolution profile is kept per monitor, because a 4K screen and a laptop screen need different sizes.
/// </summary>
public sealed class UserPreferences(AppSettingsStore store)
{
    private const string ThemeKey = "ui.theme";
    private const string LanguageKey = "ui.language";
    private const string SyncOnStartKey = "sync.on-start";
    private const string CompactSidebarKey = "ui.sidebar.compact";
    private const string DisplayKeyPrefix = "ui.display.";
    private const string PrimeThresholdKey = "assets.prime-threshold";

    public string ThemeId
    {
        get => ThemeCatalog.Contains(store.Get(ThemeKey)) ? store.Get(ThemeKey)! : ThemeCatalog.DefaultId;
        set => store.Set(ThemeKey, ThemeCatalog.Contains(value) ? value : ThemeCatalog.DefaultId);
    }

    /// <summary>Off by default: without this choice a sync only starts from the button.</summary>
    public bool SyncOnStart
    {
        get => store.Get(SyncOnStartKey) == "true";
        set => store.Set(SyncOnStartKey, value ? "true" : "false");
    }

    /// <summary>The chosen UI language; without a choice the Windows display language decides.</summary>
    public UiLanguage Language
    {
        get => UiLanguages.FromCode(store.Get(LanguageKey)) ?? UiLanguages.FromSystem(CultureInfo.CurrentUICulture);
        set => store.Set(LanguageKey, UiLanguages.Code(value));
    }

    /// <summary>From which stack value an ordinary item counts as a prime piece in the asset list.</summary>
    public decimal PrimeThreshold
    {
        get => decimal.TryParse(store.Get(PrimeThresholdKey), NumberStyles.Number, CultureInfo.InvariantCulture, out var stored) && stored >= 0m
            ? stored
            : PrimePieces.DefaultThreshold;
        set => store.Set(PrimeThresholdKey, Math.Max(0m, value).ToString(CultureInfo.InvariantCulture));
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
