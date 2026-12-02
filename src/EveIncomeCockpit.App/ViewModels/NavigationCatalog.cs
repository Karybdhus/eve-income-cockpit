namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// The sidebar entries in plan order. Modules that are not built yet show an honest placeholder.
/// </summary>
internal static class NavigationCatalog
{
    public static IReadOnlyList<NavigationItem> Create(AppServices services, ShellViewModel shell)
    {
        return
        [
            Placeholder(UiText.Overview, "Ü", "1"),
            Placeholder(UiText.Income, "€", "1"),
            Placeholder(UiText.Assets, "V", "2"),
            Placeholder(UiText.Contracts, "≡", "3"),
            Placeholder(UiText.Trading, "⇄", "5"),
            Placeholder(UiText.Industry, "⚙", "6"),
            Placeholder(UiText.Sessions, "◷", "7"),
            Placeholder(UiText.PlanetaryIndustryShort, "◎", "9"),
            Placeholder(UiText.CorporationShort, "◆", "8"),
            new NavigationItem(UiText.Characters, "☺", () => new CharactersPageViewModel(services)),
            new NavigationItem(UiText.Settings, "⚑", () => new SettingsPageViewModel(shell)),
        ];
    }

    private static NavigationItem Placeholder(string title, string glyph, string module)
    {
        return new NavigationItem(title, glyph, () => new PlaceholderPageViewModel(title, UiText.ComingWithModule(module)));
    }
}
