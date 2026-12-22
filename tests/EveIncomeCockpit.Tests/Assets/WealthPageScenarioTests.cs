using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Assets;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels.Assets;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Assets;

/// <summary>
/// The wealth page on a fixed, synthetic data set, driven like a user: every period button and character
/// checkbox is switched and the shown values are checked against numbers worked out by hand.
/// Alpha is measured daily since 20 Nov and hourly on 10 Dec; Beta joins on 8 Dec. "Now" is 10 Dec, 13:00 Berlin.
/// </summary>
public sealed class WealthPageScenarioTests : IDisposable
{
    private static readonly AssetValue NoAssets = new(0m, 0m, new Dictionary<WealthCategory, decimal>(), 0, 0, 0);
    private static readonly DateTimeOffset FirstDay = new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly WealthPageViewModel _page;

    public WealthPageScenarioTests()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin"));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        AddCharacter("1", "Alpha");
        AddCharacter("2", "Beta");

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        SaveSnapshots(stores.Wealth);

        var settings = new AppSettingsStore(_database.FilePath, clock);
        var contracts = new ContractBook(new ContractStore(_database.FilePath), stores.Wallet, stores.Types, stores.Prices);
        var report = new WealthReport(stores, new CharacterStore(_database.FilePath, clock), contracts, clock);
        _page = new WealthPageViewModel(report, new UserPreferences(settings), new ColumnLayoutStore(settings));
    }

    [Fact]
    public void Today_starts_at_the_last_stand_before_midnight_and_shows_one_point_per_hour()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[0]);

        Assert.True(_page.HistoryShowsTimes);
        Assert.Equal([1190m + 5000m, 1191m + 5000m, 1192m + 5000m, 1193m + 5000m, 1193m + 5500m, 1200m + 5500m], _page.History.Select(point => point.Secured));
        Assert.Equal(UiText.Isk(6700m), _page.Total);
        Assert.Equal(UiText.WealthChangeDetail(510m, false), SecuredChange());
        Assert.Equal(UiText.SignedShortIsk(510m), _page.ChangeTotal);
    }

    // The parts of the change add up to its total and scale against the largest of them.
    [Fact]
    public void The_change_is_listed_by_kind_of_wealth_with_sell_orders()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[0]);

        Assert.Equal(UiText.WealthCategoryName(WealthCategory.Wallet), _page.Changes[0].Name);
        Assert.Equal(UiText.SignedShortIsk(510m), _page.Changes[0].Amount);
        Assert.Equal(1d, _page.Changes[0].Fraction);
        Assert.Contains(_page.Changes, row => row.Name == UiText.PendingWealth && row.Fraction == 0d);
    }

    [Fact]
    public void Overall_wealth_follows_the_ticked_characters()
    {
        Assert.Equal(UiText.Isk(6700m), Tile(UiText.OverallWealth).Value);

        _page.Characters.Single(toggle => toggle.Name == "Beta").IsSelected = false;

        Assert.Equal(UiText.Isk(1200m), Tile(UiText.OverallWealth).Value);
    }

    [Fact]
    public void Seven_days_show_one_point_per_day_and_say_that_beta_was_first_measured_inside()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[1]);

        Assert.False(_page.HistoryShowsTimes);
        Assert.Equal(8, _page.History.Count);
        Assert.DoesNotContain(_page.History, point => point.GapBefore);
        Assert.Equal(UiText.Isk(6700m), _page.Total);
        Assert.Equal(UiText.WealthChangeDetail(570m, true), SecuredChange());
    }

    [Fact]
    public void Unticking_a_character_removes_it_from_total_history_and_change()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[1]);

        _page.Characters.Single(toggle => toggle.Name == "Beta").IsSelected = false;

        Assert.Equal(UiText.Isk(1200m), _page.Total);
        Assert.Equal(1200m, _page.History[^1].Secured);
        Assert.Equal(UiText.WealthChangeDetail(70m, false), SecuredChange());
    }

    [Fact]
    public void Longer_periods_reach_further_back_while_the_total_stays_the_stand_of_today()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);
        var thirtyDays = _page.History.Count;
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[1]);

        Assert.Equal(21, thirtyDays);
        Assert.Equal(UiText.Isk(6700m), _page.Total);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void Periods_reaching_before_the_first_measurement_start_the_history_there(int fixedPeriod)
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[fixedPeriod]);

        Assert.Equal(FirstDay, _page.HistoryFrom);
        Assert.Equal(21, _page.History.Count);
        Assert.Equal(UiText.WealthChangeDetail(700m, true), SecuredChange());
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private string SecuredChange()
    {
        return Tile(UiText.SecuredWealth).Detail;
    }

    private KpiTileViewModel Tile(string label)
    {
        return _page.Tiles.Single(tile => tile.Label == label);
    }

    // Alpha: 1000 + 10 per day at 10:00 UTC, plus 06-08 UTC on the last day; Beta: 5000 on 8 Dec, 5500 on 10 Dec.
    private static void SaveSnapshots(WealthStore store)
    {
        for (var day = 0; day <= 20; day++)
        {
            store.Save(Snapshot("1", FirstDay.AddDays(day), 1000m + (10m * day)));
        }

        var lastDay = FirstDay.AddDays(20);
        store.Save(Snapshot("1", lastDay.AddHours(-4), 1191m));
        store.Save(Snapshot("1", lastDay.AddHours(-3), 1192m));
        store.Save(Snapshot("1", lastDay.AddHours(-2), 1193m));
        store.Save(Snapshot("2", FirstDay.AddDays(18), 5000m));
        store.Save(Snapshot("2", lastDay.AddHours(-1), 5500m));
    }

    private static WealthSnapshot Snapshot(string characterId, DateTimeOffset at, decimal wallet)
    {
        return new WealthSnapshot(characterId, at, wallet, NoAssets, 0m, 0m);
    }

    private void AddCharacter(string characterId, string name)
    {
        _database.Execute(
            "INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + $"VALUES ('{characterId}', '{name}', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");
    }
}
