using Avalonia.Media;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.App.ViewModels.Assets;
using EveIncomeCockpit.App.ViewModels.Income;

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
            new NavigationItem(UiText.Overview, NavigationIcons.Overview, () => new IncomeOverviewViewModel(services.IncomeReport, new ColumnLayoutStore(services.Settings))),
            new NavigationItem(UiText.Income, NavigationIcons.Income, () => new IncomePaymentsViewModel(services.IncomeReport, new ColumnLayoutStore(services.Settings))),
            new NavigationItem(UiText.Assets, NavigationIcons.Assets, () => new WealthPageViewModel(services.WealthReport, new UserPreferences(services.Settings), new ColumnLayoutStore(services.Settings))),
            Placeholder(UiText.Contracts, NavigationIcons.Contracts, "3"),
            Placeholder(UiText.Trading, NavigationIcons.Trading, "5"),
            Placeholder(UiText.Industry, NavigationIcons.Industry, "6"),
            Placeholder(UiText.Sessions, NavigationIcons.Sessions, "7"),
            Placeholder(UiText.PlanetaryIndustryShort, NavigationIcons.Planets, "9"),
            Placeholder(UiText.CorporationShort, NavigationIcons.Corporation, "8"),
            new NavigationItem(UiText.Characters, NavigationIcons.Characters, () => new CharactersPageViewModel(services)),
            new NavigationItem(UiText.Settings, NavigationIcons.Settings, () => new SettingsPageViewModel(shell)),
        ];
    }

    private static NavigationItem Placeholder(string title, Geometry icon, string module)
    {
        return new NavigationItem(title, icon, () => new PlaceholderPageViewModel(title, UiText.ComingWithModule(module)));
    }
}
