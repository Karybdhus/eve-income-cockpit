using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Core.Mining;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Mining;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Provenance;
using EveIncomeCockpit.Tests.Storage;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;

namespace EveIncomeCockpit.Tests.Industry;

/// <summary>
/// Alpha buys 1000 Nocxium at 5 on 1 Dec and starts 10 runs of blueprint 681 (86 Nocxium per run, ME 10) at an NPC
/// station on 2 Dec: it consumes 774 Nocxium (3870). The job fees are 100 and 30. On 3 Dec it delivers 10 units of
/// type 165 that cost (3870 + 130) / 10 = 400 each; on 4 Dec Alpha sells 4 of them.
/// </summary>
public sealed class IndustryScenarioTests : IDisposable
{
    private const int Nocxium = 38;
    private const int Product = 165;
    private const long Alpha = 1;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly AssetModuleStores _stores;
    private readonly IndustryStores _industry;
    private readonly ProvenanceBook _provenance;

    public IndustryScenarioTests()
    {
        var clock = new FixedClock(Day.AddDays(5));
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _stores = AssetModuleFixture.Stores(_database.FilePath);
        _industry = IndustryStores.Open(_database.FilePath, clock);

        _stores.Wallet.SaveTransactions(
        [
            new WalletTransaction(1, Alpha, Day, Nocxium, 1_000, 5m, Stranger, IndustrySamples.NpcStation, IsBuy: true, IsPersonal: true, 10),
            new WalletTransaction(2, Alpha, Day.AddDays(3), Product, 4, 1_000m, Stranger, IndustrySamples.NpcStation, IsBuy: false, IsPersonal: true, 20),
        ]);
        _stores.Wallet.SaveJournal([Fee(1, "manufacturing", -100m), Fee(2, "industry_job_tax", -30m)]);
        _industry.Blueprints.Replace("1", Day, [new OwnedBlueprint(507, 681, IndustrySamples.NpcStation, "Hangar", -1, 10, 20, -1)]);
        var job = IndustrySamples.Job(7, Day.AddDays(1), station: IndustrySamples.NpcStation, product: Product) with { Blueprint = new JobBlueprint(507, 681, IndustrySamples.NpcStation) };
        _industry.Jobs.SaveObserved("1", Day.AddDays(2), [job]);

        var contracts = new ContractBook(new ContractStore(_database.FilePath), _stores.Wallet, _stores.Types, _stores.Prices);
        _provenance = ProvenanceFixture.Book(_database.FilePath, contracts, _stores, clock);
    }

    [Fact]
    public void Delivered_output_costs_its_consumed_materials_and_fees()
    {
        var ledger = _provenance.Load(new HashSet<long> { Alpha });

        var sale = ledger.CoverBySale["tx:2"];
        Assert.Equal(4, sale.QuantityFrom(LotOrigin.Industry));
        Assert.Equal(1_600m, sale.CostFrom(LotOrigin.Industry));
        Assert.Equal(774, ledger.CoverBySale["job:7:in:38"].PurchasedQuantity);
        Assert.Equal(226, ledger.Remaining.Single(lot => lot.TypeId == Nocxium).Quantity);
        Assert.Equal(400m, ledger.Remaining.Single(lot => lot.TypeId == Product).UnitCost);
    }

    // The first scan on 5 Dec holds the 6 unsold units; the 4 sold on 4 Dec are own output, not opening stock.
    [Fact]
    public void Output_sold_before_the_first_scan_is_an_industry_sale()
    {
        _stores.Assets.SaveScan("1", Day.AddDays(4), [AssetSamples.InStation(1, Product, 6)]);

        var ledger = _provenance.Load(new HashSet<long> { Alpha });

        Assert.Equal(4, ledger.CoverBySale["tx:2"].QuantityFrom(LotOrigin.Industry));
        Assert.DoesNotContain(ledger.Lots, lot => lot.TypeId == Product && lot.Origin == LotOrigin.OpeningStock);
    }

    // Never seen in a library scan: ME 0, so 10 runs take 860 Nocxium (4300) and a unit costs (4300 + 130) / 10.
    [Fact]
    public void A_blueprint_never_seen_runs_with_me_zero()
    {
        _database.Execute("DELETE FROM blueprint_efficiencies;");

        var ledger = _provenance.Load(new HashSet<long> { Alpha });

        Assert.Equal(860, ledger.CoverBySale["job:7:in:38"].PurchasedQuantity);
        Assert.Equal(1_772m, ledger.CoverBySale["tx:2"].CostFrom(LotOrigin.Industry));
        Assert.Equal(443m, ledger.Remaining.Single(lot => lot.TypeId == Product).UnitCost);
    }

    // Opening stock and own mining were never bought: as material they cost nothing.
    [Fact]
    public void Materials_that_were_not_bought_cost_nothing()
    {
        _database.Execute("DELETE FROM wallet_transactions WHERE transaction_id = 1;");

        var ledger = _provenance.Load(new HashSet<long> { Alpha });

        Assert.Equal(774, ledger.CoverBySale["job:7:in:38"].Uncovered);
        Assert.Equal(13m, ledger.Remaining.Single(lot => lot.TypeId == Product).UnitCost);
    }

    // 774 Nocxium mined on 30 Nov are older than the purchase, yet the job uses the bought units first: the product
    // still costs 400 a unit and the mined units stay as free stock.
    [Fact]
    public void A_job_uses_bought_materials_before_older_free_ones()
    {
        new MiningLedgerStore(_database.FilePath).SaveObserved("1", Day, [new MiningEntry(Alpha, DateOnly.FromDateTime(Day.UtcDateTime.AddDays(-1)), 30000142, Nocxium, 774)]);

        var ledger = _provenance.Load(new HashSet<long> { Alpha });

        Assert.Equal(774, ledger.CoverBySale["job:7:in:38"].PurchasedQuantity);
        Assert.Equal(400m, ledger.Remaining.Single(lot => lot.TypeId == Product).UnitCost);
        Assert.Equal(774, ledger.Remaining.Where(lot => lot.TypeId == Nocxium && lot.Origin == LotOrigin.Mining).Sum(lot => lot.Quantity));
    }

    // Planetary goods bought for a job carry their price into it, and only jobs may use them: the 100 units sold on
    // 3 Dec are own production. The 226 units no job used stay a planetary cost and no stock of the other areas.
    [Fact]
    public void Bought_planetary_goods_are_material_cost_of_jobs_and_never_cover_a_sale()
    {
        _stores.Types.Save(new ItemType(Nocxium, 1042, EveIds.CategoryPlanetaryCommodities, null, "Test commodity", "Testware"));
        _stores.Wallet.SaveTransactions([new WalletTransaction(3, Alpha, Day.AddDays(2), Nocxium, 100, 6m, Stranger, IndustrySamples.NpcStation, IsBuy: false, IsPersonal: true, 30)]);

        var ledger = _provenance.Load(new HashSet<long> { Alpha });

        Assert.Equal(774, ledger.CoverBySale["job:7:in:38"].PurchasedQuantity);
        Assert.Equal(400m, ledger.Remaining.Single(lot => lot.TypeId == Product).UnitCost);
        Assert.Equal(100, ledger.CoverBySale["tx:3"].Uncovered);
        Assert.DoesNotContain(ledger.Remaining, lot => lot.TypeId == Nocxium);
        var left = Assert.Single(ledger.PlanetaryPurchases);
        Assert.Equal((226L, (decimal?)1_130m), (left.Quantity, left.Cost));
    }

    [Fact]
    public void A_cancelled_job_keeps_its_materials_and_their_cost_is_a_loss()
    {
        var cancelled = IndustrySamples.Job(8, Day.AddDays(1).AddHours(1), station: IndustrySamples.NpcStation, product: Product, status: IndustryJobStatus.Cancelled, runs: 2) with
        {
            Blueprint = new JobBlueprint(507, 681, IndustrySamples.NpcStation),
        };
        _industry.Jobs.SaveObserved("1", Day.AddDays(2), [cancelled]);

        var ledger = _provenance.Load(new HashSet<long> { Alpha });
        var steps = ledger.Industry;
        var loss = CancelledJobLoss.Of(steps.Jobs, steps.Consumption, ledger.CoverBySale, new ReportingPeriod(Day, Day.AddDays(5)));

        Assert.Equal(155, ledger.CoverBySale["job:8:in:38"].PurchasedQuantity);
        Assert.DoesNotContain(steps.Outputs, lot => lot.SourceId == "job:8");
        Assert.Equal(new CancelledJobLoss(-775m, 0), loss);
        Assert.Equal(71, ledger.Remaining.Single(lot => lot.TypeId == Nocxium).Quantity);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static JournalEntry Fee(long id, string refType, decimal amount)
    {
        return new JournalEntry(id, Alpha, Day.AddDays(1), refType, amount, null, Alpha, null, 7, "industry_job_id", "fee", null, null, null);
    }
}
