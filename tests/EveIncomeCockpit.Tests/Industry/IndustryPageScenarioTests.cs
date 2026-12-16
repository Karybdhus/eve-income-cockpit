using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Industry;
using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Provenance;
using EveIncomeCockpit.Tests.Storage;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;

namespace EveIncomeCockpit.Tests.Industry;

/// <summary>
/// The scenario of <see cref="IndustryScenarioTests"/> on the page: 4 units of the output sell on 4 Dec for 4000 with
/// 80 sales tax. Their cost is 1600, so the market profit is 2320; a copying fee of 50 is a running cost.
/// </summary>
public sealed class IndustryPageScenarioTests : IDisposable
{
    private const long Alpha = 1;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly AssetModuleStores _stores;
    private readonly IndustryStores _industry;
    private readonly IndustryPageViewModel _page;

    public IndustryPageScenarioTests()
    {
        var clock = new FixedClock(Day.AddDays(5));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");
        var stores = _stores = AssetModuleFixture.Stores(_database.FilePath);
        var industry = _industry = IndustryStores.Open(_database.FilePath, clock);

        stores.Wallet.SaveTransactions(
        [
            new WalletTransaction(1, Alpha, Day, 38, 1_000, 5m, Stranger, IndustrySamples.NpcStation, IsBuy: true, IsPersonal: true, 10),
            new WalletTransaction(2, Alpha, Day.AddDays(3), 165, 4, 1_000m, Stranger, IndustrySamples.NpcStation, IsBuy: false, IsPersonal: true, 20),
        ]);
        stores.Wallet.SaveJournal(
        [
            Entry(1, Day.AddDays(1), "manufacturing", -100m, 7, "industry_job_id"),
            Entry(2, Day.AddDays(1), "industry_job_tax", -30m, 7, "industry_job_id"),
            Entry(3, Day.AddDays(2), "copying", -50m, 8, "industry_job_id"),
            Entry(4, Day.AddDays(3), "market_transaction", 4_000m, 2, "market_transaction_id"),
            Entry(5, Day.AddDays(3), "transaction_tax", -80m, null, null),
        ]);
        industry.Blueprints.Replace("1", Day, [new OwnedBlueprint(507, 681, IndustrySamples.NpcStation, "Hangar", -1, 10, 20, -1)]);
        var job = IndustrySamples.Job(7, Day.AddDays(1), station: IndustrySamples.NpcStation, product: 165) with { Blueprint = new JobBlueprint(507, 681, IndustrySamples.NpcStation) };
        industry.Jobs.SaveObserved("1", Day.AddDays(2), [job]);

        var contracts = new ContractBook(new ContractStore(_database.FilePath), stores.Wallet, stores.Types, stores.Prices);
        var trading = new TradingBook(ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock), contracts, stores.Wallet);
        File.WriteAllText(Path.Combine(_database.Folder, BlueprintNpcPrices.FileName), "# CCP static data build 99999999. blueprint, NPC base price\n681\t1500.0\n");
        var report = new IndustryReport(stores.Wallet, new CharacterStore(_database.FilePath, clock), contracts, trading, industry, stores, clock,
            new BlueprintNpcPrices(_database.Folder));
        _page = new IndustryPageViewModel(report, new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, clock)));
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);
    }

    [Fact]
    public void The_result_shows_profit_after_cost_and_running_fees()
    {
        Assert.Equal(UiText.Isk(2_320m - 50m), _page.Tiles[0].Value);
        Assert.Equal(UiText.Isk(4_000m), _page.Tiles[1].Value);
        Assert.Equal(UiText.Isk(-130m), _page.Tiles[2].Value);
        Assert.Equal(UiText.TableIsk(2_320m), _page.Products.Rows.Single().Profit);
    }

    [Fact]
    public void A_sold_product_without_known_cost_is_listed_with_unknown_cost_and_profit()
    {
        _database.Execute("DELETE FROM wallet_journal WHERE ref_id IN (1, 2);");

        _page.Period.SelectCommand.Execute(_page.Period.Fixed[0]);
        _page.Period.SelectCommand.Execute(_page.Period.Fixed[2]);

        var product = _page.Products.Rows.Single();
        Assert.Equal((UiText.TableIsk(4_000m), UiText.NotFetched, UiText.NotFetched), (product.Revenue, product.Cost, product.Profit));
        Assert.True(_page.HasUnknownProductCost);
    }

    [Fact]
    public void Jobs_and_the_library_are_listed_with_the_output_cost()
    {
        var job = _page.Jobs.Rows.Single();

        Assert.Equal(UiText.TableIsk(400m), job.UnitCost);
        Assert.Equal(UiText.TableIsk(130m), job.Fee);
        Assert.Equal(UiText.BlueprintOriginalShort, _page.Library.Rows.Single().Kind);
    }

    // Originals count only in the library, at what an NPC seeds them for.
    [Fact]
    public void The_library_shows_each_original_at_its_npc_value_and_the_total()
    {
        Assert.Equal(UiText.TableIsk(1_500m), _page.Library.Rows.Single().NpcValue);
        Assert.Equal(UiText.LibraryNpcValue(1_500m), _page.LibraryValue);
    }

    [Fact]
    public void A_profile_with_an_invalid_factor_is_not_saved()
    {
        var editor = _page.Structures;
        editor.Name = "Sotiyo";
        editor.FactorText = "1,2";

        editor.SaveCommand.Execute(null);
        Assert.True(editor.HasError);

        editor.FactorText = "0,94842";
        editor.SaveCommand.Execute(null);
        Assert.Equal(UiText.Factor(0.94842m), editor.Profiles.Single().Factor);
    }

    [Fact]
    public void Choosing_a_known_structure_and_its_rig_fills_in_the_profile_and_suggests_the_factor()
    {
        AddLowSecSotiyoJob();
        var editor = _page.Structures;
        editor.Load();

        editor.Facility = editor.Facilities.Single(choice => choice.FacilityId == IndustrySamples.Sotiyo);
        editor.Rig = editor.RigChoices.Single(choice => choice.Tier == RigTier.Tech2);

        Assert.Equal("Forge", editor.Name);
        Assert.Equal(UiText.SystemWithSecurity("Amamake", 0.4m), editor.System);
        Assert.Equal("Sotiyo", editor.StructureType);
        Assert.Equal(UiText.Factor(0.99m * (1m - 0.024m * 1.9m)), editor.FactorText);
    }

    [Fact]
    public void Editing_a_saved_profile_keeps_its_factor_even_if_the_suggestion_differs()
    {
        AddLowSecSotiyoJob();
        var editor = _page.Structures;
        editor.Load();
        editor.Facility = editor.Facilities.Single(choice => choice.FacilityId == IndustrySamples.Sotiyo);
        editor.Rig = editor.RigChoices.Single(choice => choice.Tier == RigTier.Tech1);
        editor.FactorText = "0,95";
        editor.SaveCommand.Execute(null);

        editor.EditCommand.Execute(editor.Profiles.Single());

        Assert.Equal(UiText.Factor(0.95m), editor.FactorText);
        Assert.Equal(RigTier.Tech1, editor.Rig.Tier);
        Assert.True(editor.HasFactorBasis);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private void AddLowSecSotiyoJob()
    {
        _industry.Jobs.SaveObserved("1", Day.AddDays(3), [IndustrySamples.Job(9, Day.AddDays(3), station: IndustrySamples.Sotiyo)]);
        _stores.Locations.SaveStructure(IndustrySamples.Sotiyo, "Forge", 35827, 30002537);
        _stores.Locations.SaveSystem(30002537, "Amamake", 0.4m);
    }

    private static JournalEntry Entry(long id, DateTimeOffset at, string refType, decimal amount, long? contextId, string? contextType)
    {
        return new JournalEntry(id, Alpha, at, refType, amount, null, null, null, contextId, contextType, "synthetic", null, null, null);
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
