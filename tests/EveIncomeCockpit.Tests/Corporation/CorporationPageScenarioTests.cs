using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Corporation;
using EveIncomeCockpit.App.ViewModels.Corporation;
using EveIncomeCockpit.Core.Corporation;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Corporation;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Corporation;

/// <summary>
/// "Now" is 10 Dec. Alpha (Accountant, connected) opens "Alpha Corp" with 1,000 in the master wallet and 300 in
/// division 2; a member donated 500 on 8 Dec and the corp paid 120 for a contract on 1 Dec. Beta (disconnected,
/// Director) once opened "Beta Corp". The page drives the period buttons.
/// </summary>
public sealed class CorporationPageScenarioTests : IDisposable
{
    private const long AlphaCorp = 98000001;
    private const long BetaCorp = 98000002;
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly CorporationStore _store;
    private readonly CorporationPageViewModel _page;

    public CorporationPageScenarioTests()
    {
        var clock = new FixedClock(Now);
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) VALUES "
            + "('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z'), ('2', 'Beta', 'owner', '[]', 0, '2026-11-20T00:00:00Z');");

        _store = new CorporationStore(_database.FilePath);
        _store.SaveAccess(new CorporationAccess(1, AlphaCorp, "Alpha Corp", ["Accountant"], OpensFinances: true, Now));
        _store.SaveAccess(new CorporationAccess(2, BetaCorp, "Beta Corp", ["Director"], OpensFinances: true, Now));
        _store.SaveBalances(AlphaCorp, new Dictionary<int, decimal> { [1] = 1_000m, [2] = 300m, [3] = 0m, [4] = 0m, [5] = 0m, [6] = 0m, [7] = 0m });
        _store.SaveJournal([
            new CorporationJournalEntry(1, AlphaCorp, 1, Now.AddDays(-2), "player_donation", 500m, 1, AlphaCorp, "synthetic"),
            new CorporationJournalEntry(2, AlphaCorp, 2, Now.AddDays(-9), "contract_price_payment_corp", -120m, AlphaCorp, 3, "synthetic")]);

        _page = new CorporationPageViewModel(new CorporationReport(_store, new CharacterStore(_database.FilePath, clock), clock));
    }

    [Fact]
    public void Only_corporations_opened_by_a_connected_character_are_shown()
    {
        Assert.Equal(["Alpha Corp"], _page.Corporations.Select(choice => choice.Name));
        Assert.False(_page.HasChoice);
        Assert.Equal(UiText.CorporationGrantedBy(["Alpha"]), _page.GrantedBy);
        Assert.Equal(UiText.Isk(1_300m), _page.Tiles[0].Value);
        Assert.Equal(UiText.DivisionName(1, null), _page.Divisions[0].Text);
    }

    [Fact]
    public void The_period_buttons_change_the_money_and_an_empty_period_moved_nothing()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        Assert.Equal(UiText.Isk(500m), _page.Tiles[1].Value);
        Assert.Equal(UiText.Isk(-120m), _page.Tiles[2].Value);
        Assert.Equal(UiText.Isk(380m), _page.Tiles[3].Value);
        Assert.Equal(2, _page.Latest.Count);

        _page.Period.SelectCommand.Execute(_page.Period.Fixed[0]);

        Assert.Equal(UiText.Isk(0m), _page.Tiles[1].Value);
        Assert.False(_page.HasEntries);
        Assert.Equal(UiText.Isk(1_300m), _page.Tiles[0].Value);
    }

    [Fact]
    public void A_withdrawn_access_hides_the_corporation()
    {
        _store.WithdrawAccess("1");

        _page.Refresh();

        Assert.False(_page.HasCorporation);
        Assert.Empty(_page.Corporations);
    }

    public void Dispose()
    {
        _database.Dispose();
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
