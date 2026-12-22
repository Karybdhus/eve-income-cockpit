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
    private const string PrimeThresholdKey = "assets.prime-threshold";
    private const string WindowPlacementKey = "ui.window";
    private const string TradingBreakdownKey = "ui.trading.breakdown-open";
    private const string BetaUpdatesKey = "updates.beta";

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

    /// <summary>Whether the card on how the trading profit comes about is unfolded; open until the user closes it.</summary>
    public bool TradingBreakdownOpen
    {
        get => store.Get(TradingBreakdownKey) != "false";
        set => store.Set(TradingBreakdownKey, value ? "true" : "false");
    }

    /// <summary>Whether the user chose to receive beta versions; null until they decide (see UpdateChannel).</summary>
    public bool? BetaUpdates
    {
        get => store.Get(BetaUpdatesKey) switch
        {
            "true" => true,
            "false" => false,
            _ => null,
        };
        set => store.Set(BetaUpdatesKey, value switch
        {
            true => "true",
            false => "false",
            null => "",
        });
    }

    /// <summary>The main window's size and position from the last session; null before the first close.</summary>
    public WindowPlacement? WindowPlacement
    {
        get => WindowPlacement.Parse(store.Get(WindowPlacementKey));
        set => store.Set(WindowPlacementKey, value?.Format() ?? "");
    }
}
