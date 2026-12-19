using EveIncomeCockpit.App.Platform;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.App.ViewModels.Assets;
using EveIncomeCockpit.App.ViewModels.Buyback;
using EveIncomeCockpit.App.ViewModels.Colonies;
using EveIncomeCockpit.App.ViewModels.Contracts;
using EveIncomeCockpit.App.ViewModels.Corporation;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.App.ViewModels.Incursions;
using EveIncomeCockpit.App.ViewModels.Industry;
using EveIncomeCockpit.App.ViewModels.Loyalty;
using EveIncomeCockpit.App.ViewModels.Mining;
using EveIncomeCockpit.App.ViewModels.Provenance;
using EveIncomeCockpit.App.ViewModels.Ratting;
using EveIncomeCockpit.App.ViewModels.Sessions;
using EveIncomeCockpit.App.ViewModels.Sync;
using EveIncomeCockpit.App.ViewModels.Trading;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// The sidebar entries in plan order.
/// </summary>
internal static class NavigationCatalog
{
    public static IReadOnlyList<NavigationItem> Create(AppServices services, ShellViewModel shell)
    {
        return
        [
            new NavigationItem(UiText.Overview, NavigationIcons.Overview, () => new IncomeOverviewViewModel(services.OverviewReport, new ColumnLayoutStore(services.Settings), shell.Open)),
            new NavigationItem(UiText.Income, NavigationIcons.Income, () => new IncomePaymentsViewModel(services.IncomeReport, new ColumnLayoutStore(services.Settings))),
            new NavigationItem(UiText.Assets, NavigationIcons.Assets, () => new WealthPageViewModel(services.WealthReport, new UserPreferences(services.Settings), new ColumnLayoutStore(services.Settings))),
            new NavigationItem(UiText.Contracts, NavigationIcons.Contracts, () => new ContractsPageViewModel(services.ContractReport, new ColumnLayoutStore(services.Settings))),
            new NavigationItem(UiText.Trading, NavigationIcons.Trading, () => new TradingPageViewModel(services.TradingReport, new ColumnLayoutStore(services.Settings), FeeCalculatorFor(services))),
            new NavigationItem(UiText.StockPage, NavigationIcons.Stock, () => new ProvenancePageViewModel(services.ProvenanceReport, new ColumnLayoutStore(services.Settings))),
            new NavigationItem(UiText.Industry, NavigationIcons.Industry, () => new IndustryPageViewModel(services.IndustryReport, new ColumnLayoutStore(services.Settings))),
            new NavigationItem(UiText.Ratting, NavigationIcons.Ratting, () => new RattingPageViewModel(services.RattingReport, new ColumnLayoutStore(services.Settings))),
            new NavigationItem(UiText.IncursionsPage, NavigationIcons.Incursions, () => new IncursionPageViewModel(services.IncursionReport, new ColumnLayoutStore(services.Settings))),
            new NavigationItem(UiText.LoyaltyStorePage, NavigationIcons.LoyaltyStore, () => new LoyaltyStorePageViewModel(services.LoyaltyStoreReport, new ColumnLayoutStore(services.Settings))),
            new NavigationItem(UiText.SessionsPage, NavigationIcons.Sessions, () => new SessionsPageViewModel(services.SessionReport)),
            new NavigationItem(UiText.MiningPage, NavigationIcons.Mining, () => new MiningPageViewModel(services.MiningReport)),
            new NavigationItem(UiText.PlanetaryIndustryShort, NavigationIcons.Planets, () => new ColonyPageViewModel(services.ColonyReport)),
            new NavigationItem(UiText.CorporationShort, NavigationIcons.Corporation, () => new CorporationPageViewModel(services.CorporationReport)),
            new NavigationItem(UiText.BuybackPage, NavigationIcons.Buyback, () => new BuybackPageViewModel(services.BuybackReport, new ColumnLayoutStore(services.Settings), LinkOpener.OpenPage)),
            new NavigationItem(UiText.Sync, NavigationIcons.Sync, () => new SyncPageViewModel(services, shell.SyncBar)),
            new NavigationItem(UiText.Characters, NavigationIcons.Characters, () => new CharactersPageViewModel(services)),
            new NavigationItem(UiText.Settings, NavigationIcons.Settings, () => new SettingsPageViewModel(shell, new WalletExportImport(services.Wallet, services.ContractStore, services.Characters), new JaniceKeySettingsViewModel(services.JaniceKeys), BackupsOf(services))
            {
                Wipe = new DataWipeSettingsViewModel(services.Wipe, services.SignOut.DisconnectAllAsync, QuitApp),
            }),
        ];
    }

    private static BackupSettingsViewModel BackupsOf(AppServices services)
    {
        return new BackupSettingsViewModel(services.Restore, () => services.Backup.Create(services.DatabasePath, "manual"),
            QuitApp, services.RestoreStatus);
    }

    private static void QuitApp()
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }

    private static FeeCalculatorViewModel FeeCalculatorFor(AppServices services)
    {
        var names = services.Characters.List().ToDictionary(
            character => long.Parse(character.CharacterId, System.Globalization.CultureInfo.InvariantCulture), character => character.Name);

        return new FeeCalculatorViewModel(services.FeeBasis, names);
    }
}
