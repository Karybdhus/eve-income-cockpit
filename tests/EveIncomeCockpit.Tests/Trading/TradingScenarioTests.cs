using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.App.Trading;
using EveIncomeCockpit.App.ViewModels.Provenance;
using EveIncomeCockpit.App.ViewModels.Trading;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Provenance;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Assets;
using EveIncomeCockpit.Tests.Provenance;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Trading;

/// <summary>
/// Origin and trading pages on one hand-calculated data set, driven like a user. "Now" is 10 Dec, Jita prices:
/// Tritanium 6, faction module 1000 (frozen as opening values).
/// Alpha sold 20 Tritanium at 7 on 30 Nov (tax -1), before the first scan on 1 Dec (100 Tritanium, 1 module):
/// opening stock is 120 Tritanium at 6. Buy order (fee -12) bought 60 at 5 on 2 Dec. Sell order at 8 (fee -40,
/// SCC -8, listed 200) sold 120 on 3 Dec (tax -30) and 30 on 4 Dec (tax -10). Another broker fee of -5 on 5 Dec.
/// A courier job paid 100 on 7 Dec: no trading cost, it reduces the overall income. Listing fees go to the traded units: the buy fee makes each bought unit cost
/// 5.2; the sell fee is 0.24 per unit (-28.8 and -7.2), the 50 unsold units leave -12 as running fee with the -5.
/// Opening stock has no purchase price: its value is wealth only, so its sales cost nothing.
/// Profits: 140 - 1 = 139; 960 - 30 - 28.8 - (0 + 104) = 797.2; 240 - 10 - 7.2 - 156 = 66.8; together 1003.
/// Opening stock units are their own income: 139 + 901.2 * 100 / 120 = 890, with their tax and fees (-1 and -49).
/// Trading profit: 1003 - 890 - 17 = 96; trading fees -94 + 50 = -44. Days by trading profit: 0, 46.2, 66.8.
/// Ten bought units remain: capital 52. A second module appeared on 3 Dec.
/// </summary>
public sealed class TradingScenarioTests : IDisposable
{
    private const int Tritanium = 34;
    private const int FactionModule = 5001;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly TradingPageViewModel _trading;
    private readonly ProvenancePageViewModel _provenance;
    private readonly IncomeReport _income;
    private readonly WalletStore _wallet;
    private readonly AssignmentStore _assignments;

    public TradingScenarioTests()
    {
        var clock = new FixedClock(Now);
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) "
            + "VALUES ('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");

        var stores = AssetModuleFixture.Stores(_database.FilePath);
        stores.Types.Save(AssetSamples.Type(Tritanium, EveIds.CategoryMaterial, groupId: 18));
        stores.Types.Save(AssetSamples.Type(FactionModule, EveIds.CategoryModule, groupId: 53, metaGroupId: EveIds.MetaGroupFaction));
        stores.Prices.SaveQuote(new JitaQuote(Tritanium, 5m, 7m, Day));
        stores.Prices.SaveQuote(new JitaQuote(FactionModule, 900m, 1100m, Day));
        SaveScans(stores.Assets);
        stores.Wallet.SaveTransactions(Transactions());
        stores.Wallet.SaveJournal(Journal());
        new MarketOrderArchive(_database.FilePath).Save("1", Orders());
        var contractStore = new ContractStore(_database.FilePath);
        contractStore.SaveObserved("1", Now, [Courier()]);

        var characters = new CharacterStore(_database.FilePath, clock);
        var contracts = new ContractBook(contractStore, stores.Wallet, stores.Types, stores.Prices);
        var provenance = ProvenanceFixture.Book(_database.FilePath, contracts, stores, clock);
        _assignments = new AssignmentStore(_database.FilePath, clock);
        var trading = new TradingBook(provenance, contracts, stores.Wallet, _assignments);
        var layout = new ColumnLayoutStore(new AppSettingsStore(_database.FilePath, clock));

        var traders = new TradingCharacterStore(new AppSettingsStore(_database.FilePath, clock));
        var provenanceReport = new ProvenanceReport(provenance, characters, stores, new DropDecisionStore(_database.FilePath, clock), traders);
        _income = new IncomeReport(stores.Wallet, characters, _assignments,
            new SyncRunStore(_database.FilePath, clock), contracts, trading, stores.Types, clock);
        _trading = new TradingPageViewModel(new TradingReport(trading, characters, stores, stores.Wallet, _income, traders, clock), layout, new UserPreferences(new AppSettingsStore(_database.FilePath, clock)),
            new FeeCalculatorViewModel(new FeeBasisStore(_database.FilePath, clock), new Dictionary<long, string>()));
        _provenance = new ProvenancePageViewModel(provenanceReport, layout);
        _wallet = stores.Wallet;
    }

    [Fact]
    public void Thirty_days_show_profit_after_tax_cost_basis_and_running_costs()
    {
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[2]);

        Assert.Equal(UiText.Isk(96m), _trading.Tiles[0].Value);
        Assert.Equal(UiText.Isk(1340m), _trading.Tiles[1].Value);
        Assert.Equal(UiText.Isk(-44m), _trading.Tiles[2].Value);
        Assert.Equal(UiText.Isk(52m), _trading.Tiles[3].Value);
        Assert.Equal(UiText.CapitalDetail(96m / 52m, 5m), _trading.Tiles[3].Detail);
        Assert.False(_trading.HasTaxWarning);
        Assert.StartsWith(UiText.OpeningStockApart(890m), _trading.Tiles[0].Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void The_breakdown_card_is_open_at_first_and_stays_closed_once_folded()
    {
        var preferences = new UserPreferences(new AppSettingsStore(_database.FilePath, new FixedClock(Now)));
        Assert.True(_trading.IsBreakdownOpen);

        _trading.IsBreakdownOpen = false;

        Assert.False(preferences.TradingBreakdownOpen);
        Assert.False(_trading.IsBreakdownOpen);
    }

    [Fact]
    public void Revenue_is_split_by_the_origin_of_the_goods()
    {
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[2]);

        var revenue = new Dictionary<SaleKind, decimal> { [SaleKind.OpeningStock] = 140m, [SaleKind.Mixed] = 960m, [SaleKind.Trade] = 240m };
        var balance = new TradingBalance(revenue, new Dictionary<SaleKind, decimal>(), 0m, 0m, 0m, 0m, 0m, 0m, 0, 0);
        Assert.Equal(UiText.RevenueDetail(balance), _trading.Tiles[1].Detail);
    }

    [Fact]
    // One row per origin, so the bought units keep their own markup next to the free ones (user, 2026-12-17). The
    // 120 opening units: revenue 140 + 800, fees -1 and -49, profit 890, no price paid. The 50 bought units: revenue
    // 160 + 240, fees -9.8 and -17.2, cost 260, profit 113, markup 113 / 260.
    public void Each_origin_of_an_item_gets_its_own_row_with_its_own_prices_fees_and_markup()
    {
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[2]);

        var opening = _trading.Table.Rows.Single(row => row.Kind == UiText.SaleKindName(SaleKind.OpeningStock));
        var traded = _trading.Table.Rows.Single(row => row.Kind == UiText.SaleKindName(SaleKind.Trade));

        Assert.Equal(2, _trading.Table.Rows.Count);
        Assert.Equal((120L, UiText.NotBought, UiText.TableIsk(940m), UiText.TableIsk(-50m), UiText.TableIsk(890m), UiText.NoMarkup),
            (opening.QuantitySort, opening.Cost, opening.Revenue, opening.Fees, opening.Profit, opening.MarkupPercent));
        Assert.Equal((50L, UiText.TableIsk(260m), UiText.TableIsk(400m), UiText.TableIsk(-27m), UiText.TableIsk(113m), UiText.TablePercent(113m / 260m)),
            (traded.QuantitySort, traded.Cost, traded.Revenue, traded.Fees, traded.Profit, traded.MarkupPercent));
        Assert.Single(_trading.TopItems);
        Assert.Empty(_trading.FlopItems);
    }

    [Fact]
    public void Today_has_no_sales_and_no_profit()
    {
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[0]);

        Assert.False(_trading.HasData);
        Assert.Equal(UiText.Isk(0m), _trading.Tiles[0].Value);
        Assert.Empty(_trading.Slots);
    }

    [Fact]
    public void Thirty_days_show_one_column_per_day_whose_parts_add_up_to_the_trading_profit()
    {
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[2]);

        Assert.Equal(BucketSize.Day, _trading.SlotSize);
        Assert.Equal(96m, _trading.Slots.Sum(slot => slot.Net));
        Assert.All(_trading.Slots, slot => Assert.True(slot.SalesTax <= 0m && slot.BrokerFees <= 0m));
        Assert.Contains(_trading.Slots, slot => slot.SalesTax < 0m);
    }

    // Bought units sold: 20 of 120 on 3 Dec (160, cost 104, tax -5, fee -4.8) and 30 on 4 Dec (240, cost 156, tax -10,
    // fee -7.2). Of the listing fee of -48 the 50 unsold units leave -12; the fee of -5 has no order.
    [Fact]
    public void The_card_adds_up_line_by_line_to_the_trading_profit()
    {
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[2]);

        Assert.Equal([400m, -260m, -15m, -12m, 113m], Amounts(_trading.Breakdown!.Sales));
        Assert.Equal([113m, -12m, 0m, 0m, -5m, 96m], Amounts(_trading.Breakdown.Running));
        Assert.Equal(_trading.Tiles[0].Value, _trading.Breakdown.Running[^1].Value);

        static IEnumerable<decimal> Amounts(IReadOnlyList<BreakdownLineViewModel> lines)
        {
            decimal[] expected = [400m, -260m, -15m, -12m, 113m, 0m, -5m, 96m];

            return lines.Select(line => expected.Single(amount => UiText.Isk(amount) == line.Value));
        }
    }

    [Fact]
    public void The_fee_list_names_every_fee_newest_first_with_its_running_part()
    {
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[2]);
        _trading.ShowFeesCommand.Execute(null);

        Assert.True(_trading.IsFees);
        Assert.False(_trading.IsByItem);
        Assert.Equal(
            [(OrderFeeKind.Unknown, -5m, -5m), (OrderFeeKind.NewSellOrder, -48m, -12m), (OrderFeeKind.NewBuyOrder, -12m, 0m)],
            _trading.FeesTable.Rows.Select(row => (Enum.GetValues<OrderFeeKind>().Single(kind => UiText.FeeOccasion(kind) == row.Occasion), row.PaidSort, row.RunningSort)));
    }

    // 3 Dec holds one sale, 4 Dec another; the listing fee of the sell order was paid on 2 Dec.
    [Fact]
    public void Choosing_a_chart_column_narrows_the_tables_and_choosing_it_again_shows_all()
    {
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[2]);

        _trading.SelectSlotCommand.Execute(new DateTime(2026, 12, 4));

        Assert.True(_trading.HasSelectedSlot);
        Assert.Equal([30L], _trading.SalesTable.Rows.Select(row => row.QuantitySort));
        Assert.Equal([30L], _trading.Table.Rows.Select(row => row.QuantitySort));
        Assert.Empty(_trading.FeesTable.Rows);

        _trading.SelectSlotCommand.Execute(new DateTime(2026, 12, 4));

        Assert.False(_trading.HasSelectedSlot);
        Assert.Equal(3, _trading.SalesTable.Rows.Count);
        Assert.Equal(3, _trading.FeesTable.Rows.Count);
    }

    // On 2 Dec the user only placed orders: no sale, but the fees still show in card, chart and list.
    [Fact]
    public void A_day_with_fees_but_no_sales_shows_where_the_loss_comes_from()
    {
        _wallet.SaveJournal([Entry(500, Now.AddHours(-1), "brokers_fee", -9m)]);
        _trading.Refresh();
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[0]);

        Assert.True(_trading.HasData);
        Assert.False(_trading.HasSales);
        Assert.Equal(-9m, _trading.Slots.Single().Net);
        Assert.Single(_trading.FeesTable.Rows);
    }

    [Fact]
    public void The_sales_by_time_list_every_sale_newest_first_with_units_and_profit()
    {
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[2]);
        _trading.ShowByTimeCommand.Execute(null);

        Assert.True(_trading.IsByTime);
        Assert.False(_trading.IsByItem);
        Assert.Equal([30L, 120L, 20L], _trading.SalesTable.Rows.Select(row => row.QuantitySort));
        Assert.Equal([UiText.TableIsk(66.8m), UiText.TableIsk(797.2m), UiText.TableIsk(139m)], _trading.SalesTable.Rows.Select(row => row.Profit));
        Assert.Equal(UiText.Quantity(50), _trading.TopItems.Single().Quantity);
    }

    [Fact]
    public void Each_sale_shows_what_it_cost_so_sale_price_minus_purchase_price_plus_fees_is_its_profit()
    {
        _trading.Period.SelectCommand.Execute(_trading.Period.Fixed[2]);
        _trading.ShowByTimeCommand.Execute(null);

        var rows = _trading.SalesTable.Rows;
        Assert.All(rows, row => Assert.Equal(row.ProfitSort, row.RevenueSort + row.FeesSort - row.CostSort));
        Assert.Equal(UiText.NotBought, rows[^1].Cost);
        Assert.Equal(UiText.TableIsk(rows[0].CostSort), rows[0].Cost);
    }

    [Fact]
    public void Market_entries_in_the_income_list_name_the_item_they_moved()
    {
        var entries = _income.Load(ReportingPeriod.LastDays(30, Now, TimeZoneInfo.Utc)).Entries;

        Assert.Contains(entries, entry => entry.Detail is { } traded && traded.EndsWith("× " + UiText.Quantity(30), StringComparison.Ordinal));
        Assert.DoesNotContain(entries, entry => entry.Entry.RefType == "transaction_tax" && entry.Detail is not null);
    }

    // The mixed income list puts a sale under the origin of its goods, and purchases, fees and sales tax under trading.
    [Fact]
    public void Market_entries_are_listed_under_the_activity_they_belong_to()
    {
        _wallet.SaveJournal([Entry(500, Now.AddHours(-1), "market_escrow", -9m), Entry(501, Now.AddHours(-1), "skill_purchase", -9m)]);

        var entries = _income.Load(ReportingPeriod.LastDays(30, Now, TimeZoneInfo.Utc)).Entries;
        var sales = entries.Where(entry => entry.Entry.RefType == "market_transaction").Select(entry => entry.ListedCategory).ToList();

        Assert.Contains(IncomeCategory.TradeProfit, sales);
        Assert.Contains(IncomeCategory.OpeningStockSale, sales);
        Assert.All(
            entries.Where(entry => entry.Entry.RefType is "transaction_tax" or "brokers_fee" or "market_escrow"),
            entry => Assert.Equal(IncomeCategory.TradeProfit, entry.ListedCategory));
        Assert.Null(entries.Single(entry => entry.Entry.Id == 501).ListedCategory);
        Assert.All(entries.Where(entry => entry.Entry.RefType == "transaction_tax"), entry => Assert.Null(entry.Category));
    }

    // The 30 days start before the journal (30 Nov): a category without any entry was never read, not 0 (user, 2026-12-22).
    [Fact]
    public void The_trading_profit_reaches_the_income_overview()
    {
        var summary = _income.Load(ReportingPeriod.LastDays(30, Now, TimeZoneInfo.Utc)).Summary;

        Assert.Equal(96m, summary.Known[IncomeCategory.TradeProfit]);
        Assert.Equal(890m, summary.Known[IncomeCategory.OpeningStockSale]);
        Assert.Equal(-100m, summary.SharedCosts);
        Assert.False(summary.IsKnown(IncomeCategory.Loot));
    }

    // Selling opening stock turns wealth into ISK: it is shown, but the income total leaves it out (user, 2026-12-12).
    [Fact]
    public void Opening_stock_sales_stay_out_of_the_income_total()
    {
        var summary = _income.Load(ReportingPeriod.LastDays(30, Now, TimeZoneInfo.Utc)).Summary;

        Assert.Equal(890m, summary.Liquidation);
        Assert.Equal(summary.Known.Values.Sum() - 890m - 100m, summary.KnownTotal);
    }

    // The journal starts on 30 Nov: a quiet day after it earned 0 in every category, a day before it is unknown.
    [Fact]
    public void A_quiet_day_the_journal_covers_is_zero_and_a_day_before_it_is_unknown()
    {
        var quiet = _income.Load(ReportingPeriod.Days(new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 9), TimeZoneInfo.Utc)).Summary;
        var before = _income.Load(ReportingPeriod.Days(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 1), TimeZoneInfo.Utc)).Summary;

        Assert.All(Enum.GetValues<IncomeCategory>(), category => Assert.Equal(0m, quiet.Known[category]));
        Assert.Empty(before.Known);
    }

    // A refund the user already assigned to trading by hand counts once, not again as an automatic refund.
    [Fact]
    public void A_payment_assigned_to_trading_is_added_to_the_trading_profit()
    {
        _wallet.SaveJournal([Entry(400, Day.AddDays(4).AddHours(1), "gm_cash_transfer", 5m)]);
        _assignments.Assign(1, 400, ManualAssignment.AsIncome(IncomeCategory.TradeProfit));

        var summary = _income.Load(ReportingPeriod.LastDays(30, Now, TimeZoneInfo.Utc)).Summary;
        _trading.Refresh();

        Assert.Equal(101m, summary.Known[IncomeCategory.TradeProfit]);
        Assert.Equal(UiText.Isk(101m), _trading.Tiles[0].Value);
        Assert.EndsWith(UiText.ShortIsk(5m), _trading.Tiles[0].Detail, StringComparison.Ordinal);
    }

    // A GM transfer paying back exactly the broker fee of 5 Dec offsets it; any other GM payment waits for review.
    [Fact]
    public void A_gm_refund_of_a_broker_fee_offsets_the_fee_and_is_no_income()
    {
        _wallet.SaveJournal([Entry(400, Day.AddDays(4).AddHours(1), "gm_cash_transfer", 5m), Entry(401, Day.AddDays(4).AddHours(2), "gm_cash_transfer", 6m)]);

        var result = _income.Load(ReportingPeriod.LastDays(30, Now, TimeZoneInfo.Utc));

        Assert.Equal(101m, result.Summary.Known[IncomeCategory.TradeProfit]);
        Assert.Equal(6m, result.Summary.Unassigned);
        Assert.False(result.Entries.Single(entry => entry.Entry.Id == 400).IsOpen);
        Assert.True(result.Entries.Single(entry => entry.Entry.Id == 401).IsOpen);
    }

    // The module that appeared without a purchase is a drop without any confirmation (user, 2026-12-11).
    [Fact]
    public void The_origin_page_shows_stock_by_item_and_the_detected_drop()
    {
        Assert.Equal(UiText.Isk(1000m), _provenance.Tiles[0].Value);
        Assert.Equal(UiText.Isk(52m), _provenance.Tiles[1].Value);
        Assert.Equal(UiText.Isk(1000m), _provenance.Tiles[2].Value);
        Assert.Equal(UiText.Quantity(0), _provenance.Tiles[3].Value);
        Assert.Equal(UiText.Quantity(1), _provenance.ConfirmedDrops.Single().Quantity);
        Assert.Empty(_provenance.RejectedDrops);

        var module = _provenance.Stock.Table.Rows.Single(row => row.Dropped > 0);
        Assert.Equal(1, module.Opening);
        Assert.Equal(1, module.Dropped);
        Assert.Equal(10, _provenance.Stock.Table.Rows.Single(row => row.Bought > 0).Bought);
    }

    [Fact]
    public void Marking_a_detected_drop_as_none_keeps_it_unexplained()
    {
        _provenance.ConfirmedDrops.Single().RejectCommand.Execute(null);

        Assert.Empty(_provenance.ConfirmedDrops);
        Assert.Single(_provenance.RejectedDrops);
        Assert.Equal(UiText.Quantity(1), _provenance.Tiles[3].Value);
    }

    [Fact]
    public void A_rejected_drop_can_be_restored()
    {
        _provenance.ConfirmedDrops.Single().RejectCommand.Execute(null);
        _provenance.RejectedDrops.Single().ConfirmCommand.Execute(null);

        Assert.Single(_provenance.ConfirmedDrops);
        Assert.Empty(_provenance.RejectedDrops);
        Assert.Equal(UiText.Quantity(0), _provenance.Tiles[3].Value);
    }

    [Fact]
    public void The_origin_filter_and_search_narrow_the_table()
    {
        _provenance.Stock.SelectedFilter = _provenance.Stock.FilterOptions[2];
        Assert.Single(_provenance.Stock.Table.Rows);

        _provenance.Stock.SelectedFilter = _provenance.Stock.FilterOptions[0];
        _provenance.Stock.Search = "nothing like this";
        Assert.Empty(_provenance.Stock.Table.Rows);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static void SaveScans(AssetStore assets)
    {
        // The blueprint copy carries the Tritanium type id only to prove copies never count as stock.
        assets.SaveScan("1", Day, [AssetSamples.InStation(1, Tritanium, 100), AssetSamples.InStation(2, FactionModule, 1), AssetSamples.InStation(9, Tritanium, 1, copy: true)]);
        assets.SaveScan("1", Day.AddDays(1), [AssetSamples.InStation(1, Tritanium, 160), AssetSamples.InStation(2, FactionModule, 1)]);
        assets.SaveScan("1", Day.AddDays(2), [AssetSamples.InStation(1, Tritanium, 30), AssetSamples.InStation(2, FactionModule, 1), AssetSamples.InStation(3, FactionModule, 1)]);
        assets.SaveScan("1", Day.AddDays(3), [AssetSamples.InStation(1, Tritanium, 10), AssetSamples.InStation(2, FactionModule, 1), AssetSamples.InStation(3, FactionModule, 1)]);
    }

    // As at CCP, a transaction's own journal reference points past its sale entry; only the context id links them.
    private static List<WalletTransaction> Transactions()
    {
        return
        [
            new WalletTransaction(10, 1, Day.AddHours(-25), Tritanium, 20, 7m, 900, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 52),
            new WalletTransaction(1, 1, Day.AddHours(23), Tritanium, 60, 5m, 900, EveIds.StationJita44, IsBuy: true, IsPersonal: true, 62),
            new WalletTransaction(2, 1, Day.AddHours(47), Tritanium, 120, 8m, 900, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 102),
            new WalletTransaction(3, 1, Day.AddHours(71), Tritanium, 30, 8m, 900, EveIds.StationJita44, IsBuy: false, IsPersonal: true, 202),
        ];
    }

    private static List<MarketOrder> Orders()
    {
        return
        [
            new MarketOrder(500, Tritanium, EveIds.StationJita44, true, 5m, 0, 60, 0m, Day.AddHours(22)),
            new MarketOrder(600, Tritanium, EveIds.StationJita44, false, 8m, 50, 200, null, Day.AddHours(26)),
        ];
    }

    private static List<JournalEntry> Journal()
    {
        return
        [
            Entry(50, Day.AddHours(-25), "market_transaction", 140m, contextId: 10),
            Entry(51, Day.AddHours(-25), "transaction_tax", -1m),
            Entry(60, Day.AddHours(22), "brokers_fee", -12m),
            Entry(70, Day.AddHours(26), "brokers_fee", -40m),
            Entry(71, Day.AddHours(26), "market_provider_tax", -8m),
            Entry(100, Day.AddHours(47), "market_transaction", 960m, contextId: 2),
            Entry(101, Day.AddHours(47), "transaction_tax", -30m),
            Entry(200, Day.AddHours(71), "market_transaction", 240m, contextId: 3),
            Entry(201, Day.AddHours(71), "transaction_tax", -10m),
            Entry(300, Day.AddDays(4), "brokers_fee", -5m),
        ];
    }

    private static Contract Courier()
    {
        return new Contract(900, ContractType.Courier, ContractStatus.Finished, 1, 98000001, 0, 777, false, null, 100m, 5000m,
            Day.AddDays(5), Day.AddDays(12), Day.AddDays(6), null, "haul");
    }

    private static JournalEntry Entry(long id, DateTimeOffset at, string refType, decimal amount, long? contextId = null)
    {
        return new JournalEntry(id, 1, at, refType, amount, null, null, null, contextId, contextId is null ? null : "market_transaction_id",
            "synthetic", null, null, null);
    }
}
