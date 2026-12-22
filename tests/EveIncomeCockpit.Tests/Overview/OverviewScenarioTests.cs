using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Assets;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Overview;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Assets;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Colonies;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Contracts;
using EveIncomeCockpit.Tests.Provenance;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Overview;

/// <summary>
/// "Now" is 10 Dec. Alpha earned bounties of 1,000 on 8 Dec and 1,500 on 1 Dec, and received 500 from a stranger on
/// 9 Dec. Alpha's only colony has an expired extractor and no sync ever completed. The page drives the period buttons.
/// </summary>
public sealed class OverviewScenarioTests : IDisposable
{
    private const long Stranger = 777;
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly IncomeOverviewViewModel _page;
    private readonly IncomePaymentsViewModel _payments;
    private readonly WealthPageViewModel _wealthPage;
    private readonly AssetModuleStores _stores;
    private readonly ContractStore _contracts;

    public OverviewScenarioTests()
    {
        var clock = new FixedClock(Now);
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Wallet.SaveJournal([
            Entry(1, Now.AddDays(-2), "bounty_prizes", 1_000m),
            Entry(2, Now.AddDays(-9), "bounty_prizes", 1_500m),
            Entry(3, Now.AddDays(-1), "player_donation", 500m) with { FirstPartyId = Stranger, SecondPartyId = 1 }]);
        var colonies = new ColonyStore(_database.FilePath);
        colonies.Replace("1", Now, [new Colony(1, 40009077, 30000142, "barren", 4, Now.AddDays(-3), [new ColonyPin(1, 2848, 2268, null, Now.AddHours(-5), [])])]);

        var characters = new CharacterStore(_database.FilePath, clock);
        _stores = stores;
        _contracts = new ContractStore(_database.FilePath);
        var contracts = new ContractBook(_contracts, stores.Wallet, stores.Types, stores.Prices);
        var trading = new TradingBook(ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock), contracts, stores.Wallet);
        var income = new IncomeReport(stores.Wallet, characters, new AssignmentStore(_database.FilePath, clock),
            new SyncRunStore(_database.FilePath, clock), contracts, trading, stores.Types, clock);
        var wealthReport = new WealthReport(stores, characters, contracts, clock);
        var report = new OverviewReport(income, wealthReport, colonies, characters, clock);
        _page = new IncomeOverviewViewModel(report, new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, clock)));
        _payments = new IncomePaymentsViewModel(income, new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, clock)));
        _wealthPage = new WealthPageViewModel(
            wealthReport, new UserPreferences(new AppSettingsStore(_database.FilePath, clock)), new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, clock)));
    }

    // The income page lists every payment of the period, the one to review included; a tile filters the list.
    [Fact]
    public void The_income_page_lists_the_payments_and_a_category_tile_filters_them()
    {
        _payments.Period.SelectCommand.Execute(_payments.Period.Fixed[2]);

        Assert.Equal(UiText.Isk(2_500m), _payments.Tiles[0].Value);
        Assert.Equal(UiText.PaymentCount(3), _payments.CountText);
        var ratting = _payments.Tiles.Single(tile => tile.Category == IncomeCategory.Ratting);
        Assert.Equal(UiText.Isk(2_500m), ratting.Value);

        _payments.FilterCommand.Execute(ratting);

        Assert.Equal(UiText.PaymentCount(2), _payments.CountText);
        Assert.True(ratting.IsSelected);
        Assert.False(_payments.Tiles[0].IsSelected);

        _payments.Period.SelectCommand.Execute(_payments.Period.Fixed[1]);

        Assert.True(_payments.Tiles.Single(tile => tile.Category == IncomeCategory.Ratting).IsSelected);
        Assert.Equal(UiText.PaymentCount(1), _payments.CountText);
    }

    // Mixed is the default. The income view leaves the unresolved 500 out of its total and lists it behind its own tile;
    // the period before the oldest entry was never read, so the 30-day expenses are not fetched instead of 0.
    [Fact]
    public void The_income_page_splits_into_income_and_expenses_and_back()
    {
        _payments.Period.SelectCommand.Execute(_payments.Period.Fixed[2]);

        Assert.True(_payments.IsMixed);

        _payments.ShowViewCommand.Execute(IncomeView.Income);

        Assert.Equal(UiText.Isk(2_500m), _payments.Tiles[0].Value);
        Assert.Equal(UiText.PaymentCount(2), _payments.CountText);

        _payments.FilterCommand.Execute(_payments.Tiles.Single(tile => tile.Group == CashFlowGroup.Unresolved));

        Assert.Equal(UiText.PaymentCount(1), _payments.CountText);

        _payments.ShowViewCommand.Execute(IncomeView.Expenses);

        Assert.True(_payments.Tiles[0].IsSelected);
        Assert.Equal(UiText.PaymentCount(0), _payments.CountText);
        Assert.Equal(UiText.NotFetched, _payments.Tiles.Single(tile => tile.Group == CashFlowGroup.Purchases).Value);

        _payments.ShowViewCommand.Execute(IncomeView.Mixed);

        Assert.Equal(UiText.PaymentCount(3), _payments.CountText);
        Assert.Equal(UiText.Isk(3_000m), _payments.Totals[^1].Value);
    }

    [Fact]
    public void Seven_days_compare_every_area_with_the_seven_days_before()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[1]);

        Assert.Equal(UiText.Isk(1_000m), _page.Tiles[0].Value);
        Assert.Equal(UiText.PreviousPeriod(1_500m), _page.Tiles[0].Detail);
        var ratting = _page.Areas[0];
        Assert.Equal(UiText.CategoryName(IncomeCategory.Ratting), ratting.Name);
        Assert.Equal(UiText.SignedShortIsk(-500m), ratting.Change);
        Assert.True(ratting.IsDrop);
        Assert.Equal(UiText.Isk(500m), Tile(UiText.Unassigned).Value);
    }

    // Wealth without any snapshot is unknown, never 0; all time has nothing before it to compare with.
    [Fact]
    public void All_time_has_no_comparison_and_unknown_wealth_stays_unknown()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[4]);

        Assert.False(_page.HasPrevious);
        Assert.All(_page.Areas, area => Assert.Equal("", area.Change));
        Assert.Equal(UiText.NotFetched, Tile(UiText.SecuredWealth).Value);
        Assert.Equal(UiText.NotFetched, Tile(UiText.PendingWealth).Value);
        Assert.Equal(UiText.NotFetched, Tile(UiText.OverallWealth).Value);
    }

    // Goods put up for sale leave the secured wealth, so the overview names them beside it at the asking price. Overall
    // they count at market value (3 x 60 listed, 1 x 20 by contract): what cancelling would bring back.
    [Fact]
    public void Goods_for_sale_stand_beside_the_secured_wealth_and_in_the_overall_wealth()
    {
        _stores.Wealth.Save(Snapshot(sellPending: 300m));
        _stores.Orders.Replace("1", Now, [new MarketOrder(1, 34, EveIds.StationJita44, false, 100m, 3, 5, null, Now)]);
        _stores.Prices.SaveQuotes([new JitaQuote(34, 50m, 70m, Now), new JitaQuote(1230, 20m, 20m, Now)]);
        _contracts.SaveObserved("1", Now, [OpenSale(price: 50m)]);
        _contracts.SaveItems(1, Now, [ContractSamples.Offered(1230, 1)]);

        _page.Refresh();
        _wealthPage.Refresh();

        Assert.Equal(UiText.Isk(1_000m), Tile(UiText.SecuredWealth).Value);
        Assert.Equal(UiText.Isk(350m), Tile(UiText.PendingWealth).Value);
        Assert.Equal(UiText.PendingWealthWithContracts(50m), Tile(UiText.PendingWealth).Hint);
        Assert.Equal(UiText.MarketValueDetail(200m), Tile(UiText.PendingWealth).Detail);
        Assert.Equal(UiText.Isk(1_200m), Tile(UiText.OverallWealth).Value);
        Assert.Contains(Tile(UiText.PendingWealth), _wealthPage.Tiles);
        Assert.Contains(Tile(UiText.OverallWealth), _wealthPage.Tiles);
    }

    // Sell orders that were not read make the sum unknown instead of too low.
    [Fact]
    public void Unread_sell_orders_leave_the_overall_wealth_unknown()
    {
        _stores.Wealth.Save(Snapshot(sellPending: null));

        _page.Refresh();

        Assert.Equal(UiText.Isk(1_000m), Tile(UiText.SecuredWealth).Value);
        Assert.Equal(UiText.NotFetched, Tile(UiText.PendingWealth).Value);
        Assert.Equal(UiText.NotFetched, Tile(UiText.OverallWealth).Value);
    }

    [Fact]
    public void Hints_put_the_missing_sync_and_the_expired_colony_before_the_payment_to_review()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        Assert.Equal(
            [UiText.HintStaleSync(null), UiText.HintExpiredColonies(1), UiText.HintUnassigned(500m, 1)],
            _page.Hints.Select(hint => hint.Text));
        Assert.Equal([true, true, false], _page.Hints.Select(hint => hint.IsWarning));
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private KpiTileViewModel Tile(string label)
    {
        return _page.Tiles.Single(tile => tile.Label == label);
    }

    private static WealthSnapshot Snapshot(decimal? sellPending)
    {
        var noAssets = new AssetValue(0m, 0m, new Dictionary<WealthCategory, decimal>(), 0, 0, 0);

        return new WealthSnapshot("1", Now.AddHours(-1), 1_000m, noAssets, 0m, sellPending);
    }

    private static Contract OpenSale(decimal price)
    {
        return ContractSamples.ItemExchange(id: 1, price: price, expires: Now.AddDays(1));
    }

    private static JournalEntry Entry(long id, DateTimeOffset at, string refType, decimal amount)
    {
        return new JournalEntry(id, 1, at, refType, amount, null, null, null, null, null, "synthetic", null, null, null);
    }
}
