using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Ratting;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Ratting;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Provenance;
using EveIncomeCockpit.Tests.Storage;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;

namespace EveIncomeCockpit.Tests.Ratting;

/// <summary>
/// One ratting day of Alpha on 2 Dec: a bounty of 1000 for two officers and one ordinary rat, 100 bounty tax and an ESS
/// payout of 300. On 3 Dec a buyback of one laser (a loot type, no receipt) paid 500. Ratting total: 900 + 300 + 500.
/// A player donation of 200 on 3 Dec stays open until it is assigned, for example as an escalation sale.
/// </summary>
public sealed class RattingScenarioTests : IDisposable
{
    private const long Alpha = 1;
    private const int OfficerType = 900001;
    private const int RatType = 900002;
    private static readonly DateTimeOffset Day = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly RattingPageViewModel _page;
    private readonly AssignmentStore _assignments;

    public RattingScenarioTests()
    {
        var clock = new FixedClock(Day.AddDays(3));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Types.Save(Laser);
        stores.Types.SaveGroup(7001, 11, "Asteroid Guristas Officer");
        stores.Types.SaveGroup(7002, 11, "Asteroid Guristas Battleship");
        stores.Types.Save(new ItemType(OfficerType, 7001, 11, null, "Estamel Tharchon", "Estamel Tharchon"));
        stores.Types.Save(new ItemType(RatType, 7002, 11, null, "Dread Guristas Eliminator", "Dread Guristas Eliminator"));
        stores.Wallet.SaveJournal(Journal());
        var contractStore = new ContractStore(_database.FilePath);
        var buyback = ItemExchange(id: 11, price: 500m) with { Status = ContractStatus.Finished, DateIssued = Day.AddDays(1), DateCompleted = Day.AddDays(1) };
        contractStore.SaveObserved("1", Day.AddDays(3), [buyback]);
        contractStore.SaveItems(11, Day.AddDays(3), [Offered(Laser.TypeId, 1)]);

        var characters = new CharacterStore(_database.FilePath, clock);
        var contracts = new ContractBook(contractStore, stores.Wallet, stores.Types, stores.Prices);
        var provenance = ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock);
        var report = new RattingReport(stores.Wallet, characters, contracts, new TradingBook(provenance, contracts, stores.Wallet), provenance, stores, _assignments = new AssignmentStore(_database.FilePath, clock), clock);
        _page = new RattingPageViewModel(report, new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, clock)));
    }

    [Fact]
    public void Thirty_days_show_net_bounties_ess_and_sold_loot()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        Assert.Equal(UiText.Isk(1_700m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Isk(900m), _page.Tiles[1].Value);
        Assert.Equal(UiText.Isk(300m), _page.Tiles[2].Value);
        Assert.Equal(UiText.Isk(500m), _page.Tiles[3].Value);
        Assert.Equal([1_200m, 500m], _page.Slots.Select(slot => slot.Total));
    }

    [Fact]
    public void An_escalation_sale_assigned_by_hand_counts_as_ratting_of_its_own_kind()
    {
        _assignments.Assign(Alpha, 5, ManualAssignment.EscalationSale());

        // The page loaded on creation; choosing another period first makes it read the assignment.
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[0]);
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        Assert.Equal(UiText.Isk(1_900m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Isk(200m), _page.Tiles[4].Value);
        Assert.Equal([1_200m, 700m], _page.Slots.Select(slot => slot.Total));
        Assert.Equal(4, _page.Entries.Rows.Count);
    }

    [Fact]
    public void Special_kills_are_counted_by_rank_without_names()
    {
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        var officers = _page.Kills.Single();
        Assert.Equal(UiText.NpcRankName(Core.Ratting.NpcRank.Officer), officers.Text);
        Assert.Equal(UiText.Quantity(2), officers.Value);
        Assert.Equal(3, _page.Entries.Rows.Count);
        Assert.True(_page.HasNoDrops);
    }

    // Groups stored before names were kept count as unknown, so the next sync reads them again with their name.
    [Fact]
    public void Bounty_npc_types_and_group_names_are_read_back_for_the_lookup()
    {
        var stores = AssetModuleFixture.Stores(_database.FilePath);
        _database.Execute("INSERT INTO item_groups (group_id, category_id) VALUES (53, 7);");

        Assert.Equal([OfficerType, RatType], stores.Wallet.BountyNpcTypesOf("1").Order());
        Assert.Equal("Asteroid Guristas Officer", stores.Types.GroupNames()[7001]);
        Assert.Equal(11, stores.Types.GroupCategory(7001));
        Assert.Null(stores.Types.GroupCategory(53));
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static List<JournalEntry> Journal()
    {
        return
        [
            Entry(1, "bounty_prizes", 1_000m, Day, reason: $"{RatType}: 1,{OfficerType}: 2"),
            Entry(2, "bounty_prize_corporation_tax", -100m, Day),
            Entry(3, "ess_escrow_transfer", 300m, Day, contextId: 30000142, contextType: "system_id"),
            Entry(4, "contract_price_payment_corp", 500m, Day.AddDays(1), contextId: 11, contextType: "contract_id"),
            Entry(5, "player_donation", 200m, Day.AddDays(1)) with { FirstPartyId = 99 },
        ];
    }

    private static JournalEntry Entry(long id, string refType, decimal amount, DateTimeOffset at, string? reason = null, long? contextId = null, string? contextType = null)
    {
        return new JournalEntry(id, Alpha, at, refType, amount, null, null, Alpha, contextId, contextType, "synthetic", reason, null, null);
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
