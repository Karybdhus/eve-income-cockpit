using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Mining;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Mining;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Mining;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Mining;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Provenance;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Mining;

/// <summary>
/// "Now" is 10 Dec, Veldspar costs 10 at Jita. Alpha mined 1000 Veldspar in Jita on 1 Dec and 500 on 9 Dec, and sold
/// 1000 Veldspar on 2 Dec at 12 with a sales tax of -120: mining income 11,880. The page drives the period buttons.
/// </summary>
public sealed class MiningPageScenarioTests : IDisposable
{
    private const int Veldspar = 1230;
    private const long Jita = 30000142;
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly MiningPageViewModel _page;
    private readonly Func<Func<bool>, MiningPageViewModel> _pageWithReadMarker;

    public MiningPageScenarioTests()
    {
        var clock = new FixedClock(Now);
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Types.Save(AssetSamples.Type(Veldspar, EveIds.CategoryAsteroid, groupId: 462));
        stores.Prices.SaveQuote(new JitaQuote(Veldspar, 9m, 11m, Now));
        stores.Locations.Save(Jita, "Jita");
        var ledger = new MiningLedgerStore(_database.FilePath);
        ledger.SaveObserved("1", Now, [new MiningEntry(1, new DateOnly(2026, 12, 1), Jita, Veldspar, 1000), new MiningEntry(1, new DateOnly(2026, 12, 9), Jita, Veldspar, 500)]);
        var sold = new DateTimeOffset(2026, 12, 2, 18, 0, 0, TimeSpan.Zero);
        stores.Wallet.SaveTransactions([new WalletTransaction(1, 1, sold, Veldspar, 1000, 12m, 900, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 100)]);
        stores.Wallet.SaveJournal([Entry(100, sold, "market_transaction", 12_000m, contextId: 1), Entry(101, sold, "transaction_tax", -120m)]);

        var characters = new CharacterStore(_database.FilePath, clock);
        var contractStore = new ContractStore(_database.FilePath);
        var contracts = new ContractBook(contractStore, stores.Wallet, stores.Types, stores.Prices);
        var trading = new TradingBook(ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock), contracts, stores.Wallet);
        var income = new IncomeReport(stores.Wallet, characters, new AssignmentStore(_database.FilePath, clock),
            new SyncRunStore(_database.FilePath, clock), contracts, trading, stores.Types, clock);
        _page = new MiningPageViewModel(new MiningReport(ledger, characters, stores, income, clock));
        _pageWithReadMarker = ledgerRead => new MiningPageViewModel(new MiningReport(ledger, characters, stores, income, clock, ledgerRead: ledgerRead));
    }

    [Fact]
    public void Thirty_days_show_the_mined_value_beside_the_proven_mining_income()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        Assert.Equal(UiText.Isk(15_000m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Isk(11_880m), _page.Tiles[1].Value);
        Assert.Equal(UiText.Quantity(1_500), _page.Tiles[2].Value);
        Assert.Equal(UiText.Quantity(2), _page.Tiles[3].Value);
        Assert.Equal([10_000m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 5_000m, 0m], _page.Columns.Select(column => column.Value));
        Assert.Equal(new DateTime(2026, 12, 10), _page.Columns[^1].Start);
        Assert.EndsWith("1230", _page.Types.Single().Text, StringComparison.Ordinal);
        Assert.Equal("Alpha", _page.Characters.Single().Text);
        Assert.Equal("Jita", _page.Systems.Single().Text);
    }

    [Fact]
    public void Shorter_periods_change_the_figures_and_an_empty_day_of_a_read_ledger_is_zero()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[1]);

        Assert.Equal(UiText.Isk(5_000m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Isk(0m), _page.Tiles[1].Value);

        _page.Period.SelectCommand.Execute(_page.Period.Fixed[0]);

        Assert.Equal(UiText.Isk(0m), _page.Tiles[0].Value);
        Assert.True(_page.ShowNothingMined);
        Assert.True(_page.HasLedger);
    }

    // The ledger reaches back to 1 Dec, the journal only to 2 Dec: the whole time starts with the ledger.
    [Fact]
    public void The_whole_time_starts_at_the_first_mining_day_and_runs_to_today()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[4]);

        Assert.Equal(new DateTime(2026, 12, 1), _page.Period.CustomFrom);
        Assert.Equal(10, _page.Columns.Count);
        Assert.Equal(UiText.MiningCourse(Core.Income.BucketSize.Day), _page.CourseTitle);
    }

    // A ledger CCP returned empty was read: the figures are 0 and the page says it is empty (user, 2026-12-13).
    [Fact]
    public void An_empty_ledger_that_was_read_shows_zero_not_unknown()
    {
        _database.Execute("DELETE FROM mining_ledger;");

        var page = _pageWithReadMarker(() => true);
        page.Period.SelectCommand.Execute(page.Period.Fixed[0]);

        Assert.True(page.HasLedger);
        Assert.True(page.ShowNothingMined);
        Assert.Equal(UiText.Isk(0m), page.Tiles[0].Value);
        Assert.Equal(UiText.Quantity(0), page.Tiles[3].Value);

        var neverRead = _pageWithReadMarker(() => false);

        Assert.False(neverRead.HasLedger);
        Assert.Equal(UiText.NotFetched, neverRead.Tiles[0].Value);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static JournalEntry Entry(long id, DateTimeOffset at, string refType, decimal amount, long? contextId = null)
    {
        return new JournalEntry(id, 1, at, refType, amount, null, null, null, contextId, contextId is null ? null : "market_transaction_id",
            "synthetic", null, null, null);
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
