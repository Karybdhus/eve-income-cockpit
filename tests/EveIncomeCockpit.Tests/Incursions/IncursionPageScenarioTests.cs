using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Incursions;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels;
using EveIncomeCockpit.App.ViewModels.Incursions;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Incursions;
using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Provenance;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Incursions;

/// <summary>
/// "Now" is 15 Dec 12:00 UTC. Alpha (taxed 10 %) and Beta (no tax) fly one fleet on 14 Dec: Vanguards at 20:00 and
/// 20:12 for both, a Headquarters for Alpha at 20:25, net 67,851,000, three finished sites in 25 minutes. On 10 Dec
/// Alpha gets 10,000,000 (no known site) with 1,000,000 tax; on 1 Dec Beta a Mothership 63,000,000 with 6,300,000 tax.
/// A bounty and a daily goal on 14 Dec are no incursion. CONCORD LP: Alpha 5,000 on 12 Dec, 9,500 on 14 Dec 22:00
/// (+4,500), 2,000 on 15 Dec (spent, counts nothing); Beta read once, 1,000.
/// </summary>
public sealed class IncursionPageScenarioTests : IDisposable
{
    private const long Concord = LoyaltyInflow.Concord;
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Fleet = new(2026, 12, 14, 20, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly IncursionPageViewModel _page;
    private readonly IncomeReport _income;
    private readonly Func<IncursionPageViewModel> _pageWithoutLoyalty;

    public IncursionPageScenarioTests()
    {
        var clock = new FixedClock(Now);
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) VALUES "
            + "('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z'), ('2', 'Beta', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Wallet.SaveJournal(Journal());
        var loyalty = new LoyaltyStore(_database.FilePath);
        SaveLoyalty(loyalty);

        var characters = new CharacterStore(_database.FilePath, clock);
        var layout = new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, clock));
        _page = new IncursionPageViewModel(new IncursionReport(stores.Wallet, characters, loyalty, clock), layout);
        _pageWithoutLoyalty = () => new IncursionPageViewModel(new IncursionReport(stores.Wallet, characters, loyalty, clock), layout);

        var contracts = new ContractBook(new ContractStore(_database.FilePath), stores.Wallet, stores.Types, stores.Prices);
        var trading = new TradingBook(ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock), contracts, stores.Wallet);
        _income = new IncomeReport(stores.Wallet, characters, new AssignmentStore(_database.FilePath, clock),
            new SyncRunStore(_database.FilePath, clock), contracts, trading, stores.Types, clock);
    }

    [Fact]
    public void Seven_days_show_the_fleet_and_the_unknown_amount_with_their_taxes_sessions_and_lp()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[1]);

        Assert.Equal(UiText.Isk(76_851_000m), _page.Tiles[0].Value);
        Assert.Equal(UiText.IncursionNetDetail(83_080_000m, -6_229_000m), _page.Tiles[0].Detail);
        Assert.Equal(UiText.Quantity(6), _page.Tiles[1].Value);
        Assert.Equal(UiText.IncursionSessionsDetail(2), _page.Tiles[1].Detail);
        Assert.Equal(UiText.Quantity(4_500) + " LP", _page.Tiles[2].Value);
        Assert.Equal(UiText.LoyaltyBalanceDetail(3_000), _page.Tiles[2].Detail);

        // Two of three sites (45,234,000) in 25 minutes; the single payout of 10 Dec has no rate.
        Assert.Equal(UiText.Isk(108_561_600m), _page.Tiles[3].Value);
        Assert.Equal(UiText.IncursionRatedDetail(1, 2), _page.Tiles[3].Detail);

        Assert.Equal([9_000_000m, 67_851_000m], _page.PayoutColumns.Select(column => column.Value));
        Assert.Equal([4_500m], _page.LoyaltyColumns.Select(column => column.Value));
        Assert.Equal(6, _page.Payouts.Rows.Count);
    }

    [Fact]
    public void The_table_names_known_sites_only_and_sorts_every_column()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        var rows = _page.Payouts.Rows;
        Assert.Equal(7, rows.Count);
        Assert.Equal(UiText.DateTime(Fleet.AddMinutes(25)), rows[0].At);
        Assert.Equal(UiText.IncursionSiteName(new IncursionSite(IncursionSiteKind.Headquarters, IncursionSpace.HighSec)), rows[0].Site);
        Assert.Equal("", rows.Single(row => row.GrossSort == 10_000_000m).Site);
        Assert.Equal(4, rows.Count(row => row.Site == UiText.IncursionSiteName(new IncursionSite(IncursionSiteKind.Vanguard, IncursionSpace.HighSec))));

        _page.Payouts.SortBy(new TableSort(nameof(IncursionPayoutRowViewModel.NetSort), Descending: true));
        Assert.Equal(56_700_000m, _page.Payouts.Rows[0].NetSort);
        Assert.Equal("Beta", _page.Payouts.Rows[0].Character);

        _page.Payouts.SortBy(new TableSort(nameof(IncursionPayoutRowViewModel.TaxSort), Descending: false));
        Assert.Equal(-6_300_000m, _page.Payouts.Rows[0].TaxSort);

        _page.Payouts.SortBy(new TableSort(nameof(IncursionPayoutRowViewModel.Character), Descending: false));
        Assert.Equal("Alpha", _page.Payouts.Rows[0].Character);
    }

    [Fact]
    public void Every_period_button_changes_the_figures_and_a_quiet_day_is_zero()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[0]);

        Assert.False(_page.HasData);
        Assert.Equal(UiText.Isk(0m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Quantity(0), _page.Tiles[1].Value);
        Assert.Equal(UiText.Quantity(0) + " LP", _page.Tiles[2].Value);
        Assert.True(_page.ShowNoLoyaltyInPeriod);
        Assert.Equal(UiText.Isk(0m), _page.Tiles[3].Value);

        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);
        Assert.Equal(UiText.Isk(133_551_000m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Quantity(7), _page.Tiles[1].Value);

        _page.Period.SelectCommand.Execute(_page.Period.Fixed[4]);
        Assert.Equal(UiText.Isk(133_551_000m), _page.Tiles[0].Value);
        Assert.Equal(UiText.IncursionSessionsDetail(3), _page.Tiles[1].Detail);
    }

    // The single payout of 10 Dec alone: earned, but no session of two sites gives a rate.
    [Fact]
    public void Payouts_without_a_session_of_two_sites_leave_the_rate_unknown()
    {
        _page.Period.CustomFrom = new DateTime(2026, 12, 10);
        _page.Period.CustomTo = new DateTime(2026, 12, 10);

        Assert.Equal(UiText.Isk(9_000_000m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Unknown, _page.Tiles[3].Value);
    }

    [Fact]
    public void Without_any_lp_read_the_lp_are_unknown_not_zero()
    {
        _database.Execute("DELETE FROM loyalty_points; DELETE FROM loyalty_snapshots;");
        var page = _pageWithoutLoyalty();

        Assert.False(page.HasLoyalty);
        Assert.Equal(UiText.Unknown, page.Tiles[2].Value);
        Assert.False(page.ShowNoLoyaltyInPeriod);
    }

    // The income page and the overview count the payouts net of tax as incursions, nothing as miscellaneous.
    [Fact]
    public void The_income_summary_counts_incursions_net_of_tax_beside_the_other_categories()
    {
        var summary = _income.Load(ReportingPeriod.LastDays(7, Now, TimeZoneInfo.Utc)).Summary;

        Assert.Equal(76_851_000m, summary.Known[IncomeCategory.Incursions]);
        Assert.Equal(1_000_000m, summary.Known[IncomeCategory.Ratting]);
        Assert.Equal(150_000m, summary.Known[IncomeCategory.Misc]);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static List<JournalEntry> Journal()
    {
        return
        [
            Booked(1, 1, Fleet, IncursionRewards.PayoutRefType, 10_395_000m),
            Booked(2, 1, Fleet, IncursionRewards.TaxRefType, -1_039_500m),
            Booked(3, 2, Fleet, IncursionRewards.PayoutRefType, 10_395_000m),
            Booked(4, 1, Fleet.AddMinutes(12), IncursionRewards.PayoutRefType, 10_395_000m),
            Booked(5, 1, Fleet.AddMinutes(12), IncursionRewards.TaxRefType, -1_039_500m),
            Booked(6, 2, Fleet.AddMinutes(12), IncursionRewards.PayoutRefType, 10_395_000m),
            Booked(7, 1, Fleet.AddMinutes(25), IncursionRewards.PayoutRefType, 31_500_000m),
            Booked(8, 1, Fleet.AddMinutes(25), IncursionRewards.TaxRefType, -3_150_000m),
            Booked(9, 1, new DateTimeOffset(2026, 12, 10, 21, 0, 0, TimeSpan.Zero), IncursionRewards.PayoutRefType, 10_000_000m),
            Booked(10, 1, new DateTimeOffset(2026, 12, 10, 21, 0, 0, TimeSpan.Zero), IncursionRewards.TaxRefType, -1_000_000m),
            Booked(11, 2, new DateTimeOffset(2026, 12, 1, 19, 0, 0, TimeSpan.Zero), IncursionRewards.PayoutRefType, 63_000_000m),
            Booked(12, 2, new DateTimeOffset(2026, 12, 1, 19, 0, 0, TimeSpan.Zero), IncursionRewards.TaxRefType, -6_300_000m),
            Booked(13, 1, Fleet.AddHours(-2), "bounty_prizes", 1_000_000m),
            Booked(14, 2, Fleet.AddHours(-2), "daily_goal_payouts", 150_000m),
        ];
    }

    private static void SaveLoyalty(LoyaltyStore loyalty)
    {
        loyalty.Save("1", new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero), new Dictionary<long, long> { [Concord] = 5_000 });
        loyalty.Save("1", Fleet.AddHours(2), new Dictionary<long, long> { [Concord] = 9_500 });
        loyalty.Save("1", new DateTimeOffset(2026, 12, 15, 8, 0, 0, TimeSpan.Zero), new Dictionary<long, long> { [Concord] = 2_000 });
        loyalty.Save("2", Fleet.AddHours(2), new Dictionary<long, long> { [Concord] = 1_000 });
    }

    private static JournalEntry Booked(long id, long owner, DateTimeOffset at, string refType, decimal amount)
    {
        return new JournalEntry(id, owner, at, refType, amount, null, null, null, null, null, "synthetic", null, null, null);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow()
        {
            return now;
        }
    }
}
