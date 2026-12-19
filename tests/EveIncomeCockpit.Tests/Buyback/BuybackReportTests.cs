using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Buyback;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels.Buyback;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Buyback;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Corporation;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Corporation;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Esi;
using EveIncomeCockpit.Tests.Storage;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;

namespace EveIncomeCockpit.Tests.Buyback;

/// <summary>
/// Alpha (1) sent 1000 Tritanium for 900,000 ISK to corporation 500, a member (5) another contract with the same
/// appraisal. The appraisal's raw Jita buy value is 1,000,000.5 ISK, so 90 % allows 900,000 ISK.
/// </summary>
public sealed class BuybackReportTests : IDisposable
{
    private const long Corp = Contracts.ContractSamples.Corporation;
    private const long Member = 5;
    private const string Title = "Buyback https://janice.e-351.com/a/abc";

    private readonly TemporaryDatabase _database = new();
    private readonly string _folder = Directory.CreateTempSubdirectory("eic-groups").FullName;
    private readonly ScriptedServer _janice = new();
    private readonly HttpClient _http;
    private readonly CorporationStore _corporation;
    private readonly AssetModuleStores _stores;
    private readonly ContractStore _contracts;
    private readonly BuybackStores _buyback;
    private readonly BuybackReport _report;

    public BuybackReportTests()
    {
        var clock = new FixedClock(Issued.AddDays(1));
        File.WriteAllText(Path.Combine(_folder, ItemGroupLibrary.FileName),
            "# CCP static data build 999999999999. group, category, English name, German name\n18\t4\tMineral\tMineral\n101\t18\tMining Drone\tBergbaudrohne\n");
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");
        var stores = AssetModuleFixture.Stores(_database.FilePath);
        _stores = stores;
        stores.Types.Save(Mineral);
        stores.Types.SaveGroup(Mineral.GroupId, Mineral.CategoryId, "Mineral");

        var contracts = new ContractStore(_database.FilePath);
        _contracts = contracts;
        contracts.SaveObserved("1", Issued, [ItemExchange(id: 10, price: 900_000m) with { Title = Title }]);
        contracts.SaveItems(10, Issued, [Offered(Mineral.TypeId, 1_000)]);

        _buyback = BuybackStores.Open(_database.FilePath, clock);
        _buyback.Contracts.Save(Corp, [ItemExchange(id: 11, issuer: Member, price: 900_001m) with { Title = Title }], Issued);
        _buyback.Contracts.SaveItems(11, [Offered(Mineral.TypeId, 1_000)]);

        _corporation = new CorporationStore(_database.FilePath);
        Grant([]);

        var keys = new JaniceKeyStore(new AppSettingsStore(_database.FilePath, clock), new PlainCipher());
        keys.Save("test-key");
        _http = new HttpClient(_janice);
        _report = new BuybackReport(_buyback, contracts, new CharacterStore(_database.FilePath, clock), _corporation, stores, new ItemGroupLibrary(_folder),
            new JaniceClient(_http, keys, _buyback.Appraisals, clock), clock);
    }

    [Fact]
    public void Without_a_finance_role_only_the_own_contracts_show()
    {
        var result = _report.Load(null, openOnly: true);

        Assert.False(result.Selected!.SeesAll);
        var row = Assert.Single(result.Rows);
        Assert.Equal((10L, "Alpha"), (row.ContractId, row.Issuer));
        Assert.Equal([BuybackIssue.JitaPriceUnknown], row.Verdict.Issues);
        Assert.Equal([BuybackIssue.NotReadYet], row.Verdict.Notes);
    }

    // Names instead of ids: a member and a structure nobody could look up yet say so in words.
    [Fact]
    public void An_unknown_member_and_structure_are_named_in_words_not_by_id()
    {
        Grant(["Accountant"]);
        _buyback.Contracts.Save(Corp, [ItemExchange(id: 12, issuer: Member, price: 900_001m) with { Title = Title, StartLocationId = 1_035_000_000_001 }], Issued);

        var row = _report.Load(Corp, openOnly: true).Rows.Single(row => row.ContractId == 12);

        Assert.Equal((UiText.UnknownCharacter, UiText.UnnamedPlace(1_035_000_000_001)), (row.Issuer, row.Location));
        Assert.NotEqual(UiText.UnnamedPlace(60003760), row.Location);
    }

    [Fact]
    public async Task A_finished_contract_is_read_from_janice_once_finished_contracts_are_shown()
    {
        _contracts.SaveObserved("1", Issued, [ItemExchange(id: 10, price: 900_000m, status: ContractStatus.Finished) with { Title = Title }]);
        _janice.Reply(() => EsiFixture.Json(JaniceJsonTests.Appraisal("immediate")));

        Assert.Equal(0, _report.Load(null, openOnly: true).Unchecked);
        Assert.Equal(1, _report.Load(null, openOnly: false).Unchecked);
        await _report.CheckAsync(Corp, openOnly: false, TestContext.Current.CancellationToken);

        var row = Assert.Single(_report.Load(null, openOnly: false).Rows);
        Assert.Equal((BuybackOutcome.Passed, BuybackBasis.JanicePrices), (row.Verdict.Outcome, row.Verdict.Basis));
    }

    [Fact]
    public void Before_janice_is_read_the_stored_jita_bid_and_the_tolerance_decide()
    {
        Grant(["Accountant"]);
        _stores.Prices.SaveQuote(new JitaQuote(Mineral.TypeId, 1_000m, 1_100m, Issued));

        var result = _report.Load(Corp, openOnly: true);
        var rows = result.Rows.ToDictionary(row => row.ContractId);

        Assert.Equal((BuybackOutcome.Passed, 900_000m, BuybackBasis.JitaBuyNow), (rows[10].Verdict.Outcome, rows[10].Verdict.Allowed, rows[10].Verdict.Basis));
        Assert.Equal(BuybackOutcome.Passed, rows[11].Verdict.Outcome);
        Assert.Equal(Issued, result.JitaPricesAt);

        _buyback.Rules.Save(Corp, BuybackRules.Default with { Tolerance = 0m });
        Assert.Equal([BuybackIssue.PriceTooHigh], _report.Load(Corp, openOnly: true).Rows.Single(row => row.ContractId == 11).Verdict.Issues);
    }


    [Fact]
    public async Task With_a_finance_role_every_member_contract_is_checked_against_one_read_of_the_appraisal()
    {
        Grant(["Accountant"]);
        _janice.Reply(() => EsiFixture.Json(JaniceJsonTests.Appraisal("immediate")));

        var unreadable = await _report.CheckAsync(Corp, openOnly: true, TestContext.Current.CancellationToken);
        var rows = _report.Load(Corp, openOnly: true).Rows.ToDictionary(row => row.ContractId);

        Assert.Equal(0, unreadable);
        Assert.Single(_janice.Requests);
        Assert.Equal("test-key", _janice.Requests[0].Headers.GetValues("X-ApiKey").Single());
        Assert.Equal((BuybackOutcome.Passed, 900_000m), (rows[10].Verdict.Outcome, rows[10].Verdict.Allowed));
        Assert.Equal([BuybackIssue.PriceTooHigh], rows[11].Verdict.Issues);
    }

    [Fact]
    public void Every_group_of_the_game_can_be_chosen_even_if_no_item_of_it_was_seen()
    {
        var page = new BuybackPageViewModel(_report, new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, TimeProvider.System)), _ => { });
        var droneGroup = UiText.IsGerman ? "Bergbaudrohne" : "Mining Drone";

        page.PickGroupsCommand.Execute(null);
        page.Groups.Visible.Single(choice => choice.Name == droneGroup).Blocked = true;
        page.Groups.ApplyCommand.Execute(null);
        page.SaveRulesCommand.Execute(null);

        Assert.Equal(new HashSet<int> { 101 }, _buyback.Rules.For(Corp).BlockedGroups);
        Assert.Equal(droneGroup, page.BlockedGroups);
    }

    [Fact]
    public async Task A_group_blocked_in_the_picker_and_saved_refuses_the_contract()
    {
        _janice.Reply(() => EsiFixture.Json(JaniceJsonTests.Appraisal("immediate")));
        await _report.CheckAsync(Corp, openOnly: true, TestContext.Current.CancellationToken);
        var page = new BuybackPageViewModel(_report, new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, TimeProvider.System)), _ => { });

        page.PickGroupsCommand.Execute(null);
        page.Groups.Visible.Single(choice => choice.Name == "Mineral").Blocked = true;
        page.Groups.ApplyCommand.Execute(null);
        Assert.True(page.RulesChanged);
        page.Percent = "abc";
        page.SaveRulesCommand.Execute(null);
        Assert.Equal(UiText.BuybackPercentInvalid, page.RuleStatus);
        page.Percent = "95";
        page.Tolerance = "25";
        page.SaveRulesCommand.Execute(null);
        Assert.Equal(UiText.BuybackToleranceInvalid, page.RuleStatus);
        page.Tolerance = "1,5";
        page.SaveRulesCommand.Execute(null);

        var row = Assert.Single(_report.Load(Corp, openOnly: true).Rows);
        Assert.Equal([BuybackIssue.GroupNotTaken], row.Verdict.Issues);
        Assert.Equal(("95", "1,5", "Mineral", false), (page.Percent, page.Tolerance, page.BlockedGroups, page.RulesChanged));
    }

    public void Dispose()
    {
        _http.Dispose();
        _janice.Dispose();
        _database.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private void Grant(IReadOnlyList<string> roles)
    {
        _corporation.SaveAccess(new CorporationAccess(1, Corp, "Corp", roles, CorporationRoles.OpensFinances(roles), Issued));
    }

    private sealed class PlainCipher : ITokenCipher
    {
        public byte[] Protect(byte[] plain, byte[] context)
        {
            return plain;
        }

        public byte[] Unprotect(byte[] cipher, byte[] context)
        {
            return cipher;
        }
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
