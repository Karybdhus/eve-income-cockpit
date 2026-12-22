using System.Globalization;

using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// Loads the trading page: the market sales of a period grouped by item and origin with revenue, fees, cost basis and
/// profit, the period balance, the capital trading ties up today and the course by day. All characters count
/// as one whole. The trading profit is the one the income overview shows: beside the market it holds contract sales
/// of bought goods and payments the user assigned to trading. Once traders are marked, the capital is their stock only:
/// what another character bought for itself (ships, fittings) is no trade goods (user, 2026-12-22).
/// </summary>
public sealed class TradingReport(
    TradingBook book,
    CharacterStore characters,
    AssetModuleStores stores,
    WalletStore wallet,
    IncomeReport income,
    TradingCharacterStore traders,
    TimeProvider clock) : IPeriodReport<TradingReportResult>
{
    public TimeProvider Clock => clock;

    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return wallet.JournalRange();
    }

    public TradingReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var chosen = characters.List();
        var own = chosen.Select(character => character.EveId).ToHashSet();
        var ledger = book.Load(own);
        var sales = ledger.Sales.Where(result => period.Contains(result.Sale.Date)).ToList();
        var fees = ledger.OrderFees.Where(fee => period.Contains(fee.At)).ToList();
        var refunds = ledger.FeeRefunds.Where(refund => period.Contains(refund.At)).ToList();
        var size = TimeBuckets.SizeFor(period, sales.Select(result => result.Sale.Date).Concat(fees.Select(fee => fee.At)), clock.GetUtcNow());
        var known = stores.Types.All();

        string NameOf(int typeId) => known.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : typeId.ToString(CultureInfo.InvariantCulture);
        IncomeCategory? GoodsOf(int typeId) => ContractIncomeCategories.Of(known.GetValueOrDefault(typeId));

        DateTime SlotOf(DateTimeOffset at) => TimeBuckets.StartOf(at, size, clock.LocalTimeZone);

        var names = chosen.ToDictionary(character => character.EveId, character => character.Name);
        var balance = ledger.BalanceOf(period);
        var overall = income.Load(period).Summary.Known.GetValueOrDefault(IncomeCategory.TradeProfit, balance.TradeProfit);

        return new TradingReportResult(
            Items(sales, NameOf, GoodsOf),
            balance,
            Capital(ledger, chosen),
            Slots(sales, fees, refunds, SlotOf),
            sales.Sum(result => (result.Cover?.CostFrom(LotOrigin.MarketPurchase) ?? 0m) + (result.Cover?.CostFrom(LotOrigin.ContractPurchase) ?? 0m)))
        {
            SlotSize = size,
            OtherTradeProfit = overall - balance.TradeProfit,
            Breakdown = TradeProfitBreakdown.Of(sales, fees, refunds, period),
            ItemsBySlot = sales.GroupBy(result => SlotOf(result.Sale.Date)).ToDictionary(group => group.Key, IReadOnlyList<TradeItemRow> (group) => Items(group, NameOf, GoodsOf)),
            Fees = FeesByTime(fees, refunds, NameOf, names, SlotOf),
            Sales = SalesByTime(sales, NameOf, GoodsOf, names, SlotOf),
        };
    }

    private static readonly SaleKind[] PaidKinds = [SaleKind.Trade, SaleKind.Industry, SaleKind.LoyaltyStore];

    private static List<TradeItemRow> Items(IEnumerable<TradeResult> sales, Func<int, string> nameOf, Func<int, IncomeCategory?> goodsOf)
    {
        return sales
            .SelectMany(result => SaleParts.Of(result).Select(part => (result.Sale.TypeId, Part: part)))
            .GroupBy(entry => (entry.TypeId, entry.Part.Kind))
            .Select(group => Row(nameOf(group.Key.TypeId), group.Key.Kind, group.Select(entry => entry.Part).ToList()) with { GoodsKind = goodsOf(group.Key.TypeId) })
            .OrderByDescending(row => row.Revenue)
            .ToList();
    }

    // One item from one origin: every figure belongs to exactly the units in the row.
    private static TradeItemRow Row(string name, SaleKind kind, List<SalePart> parts)
    {
        var withProfit = parts.Where(part => part.Profit is not null).ToList();
        var profit = withProfit.Count > 0 ? withProfit.Sum(part => part.Profit!.Value) : (decimal?)null;
        var cost = withProfit.Count > 0 ? withProfit.Sum(part => part.Cost!.Value) : (decimal?)null;
        var markup = PaidKinds.Contains(kind) && profit is { } earned && cost is > 0m ? earned / cost.Value * 100m : (decimal?)null;

        return new TradeItemRow(
            name,
            kind,
            parts.Sum(part => part.Quantity),
            parts.Sum(part => part.Revenue),
            cost,
            parts.Sum(part => part.Fees),
            profit,
            withProfit.Count > 0 && withProfit.Count < parts.Count)
        {
            MarkupPercent = markup,
            TradeProfit = kind == SaleKind.Trade ? profit : null,
            TradeMarkupPercent = kind == SaleKind.Trade ? markup : null,
            NothingAcquired = kind is SaleKind.OpeningStock or SaleKind.Drop or SaleKind.OwnProduction,
        };
    }

    private static List<TradeSaleRow> SalesByTime(List<TradeResult> sales, Func<int, string> nameOf, Func<int, IncomeCategory?> goodsOf, Dictionary<long, string> characterNames, Func<DateTimeOffset, DateTime> slotOf)
    {
        return sales
            .OrderByDescending(result => result.Sale.Date)
            .ThenByDescending(result => result.Sale.TransactionId)
            .Select(result => new TradeSaleRow(
                result.Sale.Date,
                CharacterName(characterNames, result.Sale.OwnerCharacterId),
                nameOf(result.Sale.TypeId),
                result.Kind,
                result.Sale.Quantity,
                result.Profit is null ? null : result.Cost,
                result.Revenue,
                (result.Tax ?? 0m) + result.ListingFee,
                result.Profit)
            {
                SlotStart = slotOf(result.Sale.Date),
                NothingAcquired = NeverPaidFor([result]),
                GoodsKind = goodsOf(result.Sale.TypeId),
            })
            .ToList();
    }

    private static List<TradeFeeRow> FeesByTime(
        List<OrderFee> fees, List<FeeRefund> refunds, Func<int, string> nameOf, Dictionary<long, string> characterNames, Func<DateTimeOffset, DateTime> slotOf)
    {
        var paid = fees.Select(fee => new TradeFeeRow(
            fee.At, slotOf(fee.At), CharacterName(characterNames, fee.CharacterId), fee.Order is { } order ? nameOf(order.TypeId) : UiText.UnknownOrder,
            fee.Kind, fee.Order?.VolumeTotal, fee.Paid, fee.Running));
        var returned = refunds.Select(refund => new TradeFeeRow(
            refund.At, slotOf(refund.At), CharacterName(characterNames, refund.OwnerCharacterId), UiText.UnknownOrder, null, null, refund.Amount, refund.Amount));

        return paid.Concat(returned).OrderByDescending(row => row.At).ToList();
    }

    private static string CharacterName(Dictionary<long, string> names, long characterId)
    {
        return names.GetValueOrDefault(characterId, characterId.ToString(CultureInfo.InvariantCulture));
    }

    private static readonly LotOrigin[] Acquired = [LotOrigin.MarketPurchase, LotOrigin.ContractPurchase, LotOrigin.Industry, LotOrigin.LoyaltyStore];

    // Opening stock, drops and own production were never paid for. A sale whose origin is unknown may have been bought.
    private static bool NeverPaidFor(IReadOnlyList<TradeResult> sales)
    {
        return sales.All(result => result.Cover is not null)
            && sales.Sum(result => Acquired.Sum(result.Cover!.QuantityFrom)) == 0;
    }

    private TradingCapital Capital(TradingLedger ledger, IReadOnlyList<CharacterRecord> chosen)
    {
        var trading = traders.All();
        var holders = trading.Count == 0 ? chosen : chosen.Where(character => trading.Contains(character.EveId)).ToList();
        var characterIds = holders.Select(character => character.CharacterId).ToList();
        var tradingPool = trading.Count == 0 ? null : new LotPools(trading).Of(trading.First());

        var owned = CurrentHoldings.Of(stores, characterIds);
        var goods = Holdings.Trim(ledger.UnusedLots.Where(lot => tradingPool is null || lot.Pool == tradingPool).ToList(), owned)
            .Where(lot => lot.Origin is LotOrigin.MarketPurchase or LotOrigin.ContractPurchase && lot.UnitCost is not null)
            .Sum(lot => lot.UnitCost!.Value * lot.Quantity);

        return new TradingCapital(CurrentHoldings.BuyEscrow(stores, characterIds), goods);
    }

    // Each sale at its own transaction time, not at the time of the sync that read it; each fee at its booking time.
    private static List<TradeSlot> Slots(List<TradeResult> sales, List<OrderFee> fees, List<FeeRefund> refunds, Func<DateTimeOffset, DateTime> slotOf)
    {
        var traded = sales
            .Where(result => result.TradeProfit is not null)
            .Select(result => (Start: slotOf(result.Sale.Date), Tax: result.TradePart(result.Tax!.Value), Fee: result.TradePart(result.ListingFee), Profit: result.TradeProfit!.Value))
            .Select(sale => new TradeSlot(sale.Start, sale.Profit - sale.Tax - sale.Fee, sale.Tax, sale.Fee));
        var running = fees.Select(fee => fee.Kind is OrderFeeKind.NewSellOrder or OrderFeeKind.NewBuyOrder
            ? new TradeSlot(slotOf(fee.At), 0m, 0m, 0m) { OpenListingFees = fee.Running }
            : new TradeSlot(slotOf(fee.At), 0m, 0m, fee.Running));
        var returned = refunds.Select(refund => new TradeSlot(slotOf(refund.At), 0m, 0m, refund.Amount));

        return traded.Concat(running).Concat(returned)
            .GroupBy(slot => slot.Start)
            .Select(group => new TradeSlot(group.Key, group.Sum(slot => slot.Margin), group.Sum(slot => slot.SalesTax), group.Sum(slot => slot.BrokerFees))
            {
                OpenListingFees = group.Sum(slot => slot.OpenListingFees),
            })
            .OrderBy(slot => slot.Start)
            .ToList();
    }
}
