using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Contracts;
using EveIncomeCockpit.Core.Buyback;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Provenance;
using EveIncomeCockpit.Tests.Storage;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;

namespace EveIncomeCockpit.Tests.Contracts;

/// <summary>
/// The contract page and the income it feeds, on a fixed synthetic data set, driven like a user.
/// Alpha (1) and Beta (2) are the user's characters, corporation 500 runs the buyback. "Now" is 10 Dec, 13:00 Berlin.
/// 101: paid ore buyback (900, 9 Dec). 102: open buyback (400). 103: laser sold to a stranger (250, paid 2 Dec).
/// 104: courier job delivered by Beta (5M, paid 9 Dec). 105: Alpha to Beta, paid 100 (internal). 106: open, items unknown.
/// 107: courier job Alpha gave a stranger (5M reward, delivered 2 Dec). 101 cost a 10k broker fee and names a Janice appraisal.
/// </summary>
public sealed class ContractsPageScenarioTests : IDisposable
{
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly ContractsPageViewModel _page;
    private readonly IncomeReport _income;

    public ContractsPageScenarioTests()
    {
        var clock = new BerlinClock(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        AddCharacter("1", "Alpha");
        AddCharacter("2", "Beta");

        var wallet = new WalletStore(_database.FilePath);
        var types = new ItemTypeStore(_database.FilePath);
        var store = new ContractStore(_database.FilePath);
        types.Save(Veldspar);
        types.Save(Laser);
        SaveContracts(store);
        wallet.SaveJournal(Receipts());

        var characters = new CharacterStore(_database.FilePath, clock);
        var book = new ContractBook(store, wallet, types, new PriceStore(_database.FilePath), new ContractPurposeStore(_database.FilePath, clock));
        var settings = new AppSettingsStore(_database.FilePath, clock);
        var stores = AssetModuleFixture.Stores(_database.FilePath);
        var appraisals = new AppraisalStore(_database.FilePath, clock);
        appraisals.Save(new AppraisalQuote("AbC123", 1_000m, 0.9m, AppraisalQuote.JitaMarket, clock.GetUtcNow().AddDays(30)));
        var provenance = ProvenanceFixture.Book(_database.FilePath, book, stores, clock);
        _page = new ContractsPageViewModel(new ContractReport(book, provenance, characters, stores, appraisals, clock), new ColumnLayoutStore(settings));
        _income = new IncomeReport(wallet, characters, new AssignmentStore(_database.FilePath, clock), new SyncRunStore(_database.FilePath, clock), book,
            new TradingBook(provenance, book, wallet), stores.Types, clock);
    }

    [Fact]
    public void Today_shows_only_the_open_buyback_as_pending()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[0]);

        Assert.Equal(UiText.PaidWithPending(0m, 400m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Isk(400m), _page.Tiles[3].Value);
        Assert.Single(_page.Table.Rows);
    }

    [Fact]
    public void Seven_days_show_the_paid_buyback_the_courier_reward_and_the_unread_contract()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[1]);

        Assert.Equal(UiText.PaidWithPending(900m, 400m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Isk(5_000_000m), _page.Tiles[1].Value);
        Assert.Equal(UiText.Isk(-10_000m), _page.Tiles[2].Value);
        Assert.True(_page.HasIssues);
        Assert.Equal(UiText.ContractIssues(0, 1), _page.Issues);
    }

    [Fact]
    public void Thirty_days_add_the_sale_to_the_stranger_and_the_paid_courier_reward()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        Assert.Equal(UiText.PaidWithPending(1150m, 400m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Isk(-5_010_000m), _page.Tiles[2].Value);
        Assert.Equal(UiText.ContractCostsDetail(-10_000m, 5_000_000m, 0m), _page.Tiles[2].Detail);
        Assert.Equal(7, _page.Table.Rows.Count);
    }

    [Fact]
    public void Income_counts_buyback_as_mining_sale_as_loot_courier_as_service_and_internal_not_at_all()
    {
        var summary = _income.Load(ReportingPeriod.LastDays(30, new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero), BerlinClock.Zone)).Summary;

        Assert.Equal(900m, summary.Known[IncomeCategory.Mining]);
        Assert.Equal(250m, summary.Known[IncomeCategory.Loot]);
        Assert.Equal(5_000_000m, summary.Known[IncomeCategory.Service]);
        Assert.Equal(0m, summary.Unassigned);
    }

    [Fact]
    public void Filters_and_search_narrow_the_list()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        _page.SelectedPurposeFilter = _page.PurposeFilters.Single(option => option.Label == UiText.PurposeName(ContractPurpose.Buyback));
        Assert.Equal([102L, 101L], _page.Table.Rows.Select(row => row.Row.ContractId));

        _page.SelectedPurposeFilter = _page.PurposeFilters[0];
        _page.SelectedStatusFilter = _page.StatusFilters[1];
        Assert.Equal([102L, 106L], _page.Table.Rows.Select(row => row.Row.ContractId));

        _page.SelectedStatusFilter = _page.StatusFilters[0];
        _page.Search = Laser.Name(UiText.IsGerman);
        Assert.Equal(103L, _page.Table.Rows.Single().Row.ContractId);
    }

    [Fact]
    public void Selecting_a_contract_shows_its_items_payment_and_partner()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        _page.Table.SelectedRow = _page.Table.Rows.Single(row => row.Row.ContractId == 101);

        Assert.True(_page.HasDetail);
        Assert.Contains(UiText.OwnCorporation, _page.Detail!.Summary.Heading, StringComparison.Ordinal);
        Assert.StartsWith(UiText.Isk(900m), _page.Detail.Payment, StringComparison.Ordinal);
        Assert.Single(_page.Detail.Summary.Items);
        Assert.Equal(UiText.OwnCorporation, _page.Table.Rows.Single(row => row.Row.ContractId == 101).Partner);
        Assert.Equal(UiText.OutsideParty, _page.Table.Rows.Single(row => row.Row.ContractId == 103).Partner);
    }

    [Fact]
    public void Rows_show_the_kind_of_goods_collateral_and_costs_and_the_detail_links_janice()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);
        var rows = _page.Table.Rows.ToDictionary(row => row.Row.ContractId);

        Assert.Equal(UiText.ContentName(ContractContent.Ore), rows[101].Goods);
        Assert.Equal(UiText.ContentName(ContractContent.Loot), rows[103].Goods);
        Assert.Equal(UiText.ItemsUnknown, rows[106].Goods);
        Assert.Equal(UiText.TableIsk(100_000_000m), rows[107].Collateral);
        Assert.Equal(UiText.TableIsk(-5_000_000m), rows[107].Costs);
        Assert.Equal(UiText.TableIsk(-10_000m), rows[101].Costs);
        Assert.Equal("", rows[104].Costs);

        _page.Table.SelectedRow = rows[101];
        Assert.Equal(new Uri("https://janice.e-351.com/a/AbC123"), _page.Detail!.Summary.JaniceUrl);
        Assert.Contains(new ContractSummaryViewModel.Fact(UiText.DetailAppraisalShare, UiText.PercentNumber(0.9m) + " %"), _page.Detail.Summary.Facts);
    }

    [Fact]
    public void A_purpose_set_by_hand_changes_the_income_and_can_be_undone()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);
        _page.Table.SelectedRow = _page.Table.Rows.Single(row => row.Row.ContractId == 103);

        _page.Detail!.SelectedPurpose = _page.Detail.PurposeOptions.Single(option => option.Purpose == ContractPurpose.Other);

        var period = ReportingPeriod.LastDays(30, new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero), BerlinClock.Zone);
        Assert.Equal(UiText.PaidWithPending(900m, 400m), _page.Tiles[0].Value);
        Assert.Equal(250m, _income.Load(period).Summary.Unassigned);
        Assert.Contains(UiText.ManualPurposeMark, _page.Detail!.Summary.Heading, StringComparison.Ordinal);

        _page.Detail.SelectedPurpose = _page.Detail.PurposeOptions[0];
        Assert.Equal(250m, _income.Load(period).Summary.Known[IncomeCategory.Loot]);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static void SaveContracts(ContractStore store)
    {
        store.SaveObserved("1", Day,
        [
            ItemExchange(id: 101, status: ContractStatus.Finished, price: 900m) with { DateIssued = Day.AddDays(8), Title = "Ore https://janice.e-351.com/a/AbC123" },
            ItemExchange(id: 102, price: 400m, expires: Day.AddDays(19)) with { DateIssued = Day.AddDays(9) },
            ItemExchange(id: 105, assignee: 2, acceptor: 2, status: ContractStatus.Finished, price: 100m) with { DateIssued = Day.AddDays(8) },
            ItemExchange(id: 106, price: 300m, expires: Day.AddDays(19)) with { DateIssued = Day.AddDays(7) },
        ]);
        store.SaveObserved("2", Day,
        [
            ItemExchange(id: 103, issuer: 2, assignee: Stranger, acceptor: Stranger, status: ContractStatus.Finished, price: 250m) with { DateIssued = Day },
            Courier(id: 104, acceptor: 2) with { DateIssued = Day.AddDays(8) },
            Courier(id: 107, issuer: 1, acceptor: Stranger),
            ItemExchange(id: 105, assignee: 2, acceptor: 2, status: ContractStatus.Finished, price: 100m) with { DateIssued = Day.AddDays(8) },
        ]);
        store.SaveItems(101, Day, [Offered(Veldspar.TypeId, 1000)]);
        store.SaveItems(102, Day, [Offered(Veldspar.TypeId, 400)]);
        store.SaveItems(103, Day, [Offered(Laser.TypeId, 1)]);
        store.SaveItems(105, Day, [Offered(Veldspar.TypeId, 10)]);
    }

    private static List<JournalEntry> Receipts()
    {
        return
        [
            Receipt(1, 1, "contract_price_payment_corp", 900m, 101, Day.AddDays(8), firstParty: ContractSamples.Corporation),
            Receipt(2, 2, "contract_price", 250m, 103, Day.AddDays(1), firstParty: Stranger),
            Receipt(3, 2, "contract_reward", 5_000_000m, 104, Day.AddDays(8), firstParty: Stranger),
            Receipt(4, 1, "contract_price", 100m, 105, Day.AddDays(8), firstParty: 2),
            Receipt(5, 1, "contract_brokers_fee", -10_000m, 101, Day.AddDays(8), firstParty: 1),
        ];
    }

    private static JournalEntry Receipt(long id, long owner, string refType, decimal amount, long contract, DateTimeOffset at, long firstParty)
    {
        return new JournalEntry(id, owner, at, refType, amount, null, firstParty, owner, contract, "contract_id", "synthetic", null, null, null);
    }

    private void AddCharacter(string characterId, string name)
    {
        _database.Execute(
            "INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + $"VALUES ('{characterId}', '{name}', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");
    }

    private sealed class BerlinClock(DateTimeOffset now) : TimeProvider
    {
        public static TimeZoneInfo Zone { get; } = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

        public override TimeZoneInfo LocalTimeZone => Zone;

        public override DateTimeOffset GetUtcNow()
        {
            return now;
        }
    }
}
