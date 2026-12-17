using System.Globalization;

using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Core.Trading;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Trading;

/// <summary>
/// Loads the trading page: the market sales of a period grouped by item with revenue, fees, cost basis and
/// profit, the period balance, the capital trading ties up today and the course by day. All characters count
/// as one whole.
/// </summary>
public sealed class TradingReport(TradingBook book, CharacterStore characters, AssetModuleStores stores, WalletStore wallet, TimeProvider clock)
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
        var own = chosen.Select(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture)).ToHashSet();
        var ledger = book.Load(own);
        var sales = ledger.Sales.Where(result => period.Contains(result.Sale.Date)).ToList();
        var size = TimeBuckets.SizeFor(period, sales.Select(result => result.Sale.Date), clock.GetUtcNow());
        var known = stores.Types.All();

        string NameOf(int typeId) => known.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : typeId.ToString(CultureInfo.InvariantCulture);
        IncomeCategory? GoodsOf(int typeId) => ContractIncomeCategories.Of(known.GetValueOrDefault(typeId));

        var items = sales
            .GroupBy(result => result.Sale.TypeId)
            .Select(group => Row(NameOf(group.Key), group.ToList()) with { GoodsKind = GoodsOf(group.Key) })
            .OrderByDescending(row => row.Revenue)
            .ToList();

        return new TradingReportResult(
            items,
            ledger.BalanceOf(period),
            Capital(ledger, chosen.Select(character => character.CharacterId).ToList()),
            Slots(sales, RunningFeesOf(ledger, period), size),
            sales.Sum(result => (result.Cover?.CostFrom(LotOrigin.MarketPurchase) ?? 0m) + (result.Cover?.CostFrom(LotOrigin.ContractPurchase) ?? 0m)))
        {
            SlotSize = size,
            Sales = SalesByTime(sales, NameOf, GoodsOf, chosen.ToDictionary(character => character.CharacterId, character => character.Name)),
        };
    }

    private static TradeItemRow Row(string name, List<TradeResult> sales)
    {
        var withProfit = sales.Where(result => result.Profit is not null).ToList();
        var profit = withProfit.Count > 0 ? withProfit.Sum(result => result.Profit!.Value) : (decimal?)null;
        // Sales without a basis only make the profit partial; they do not turn a trade item into a mixed one.
        var kinds = sales.Select(result => result.Kind).Where(kind => kind != SaleKind.UnknownBasis).Distinct().ToList();

        return new TradeItemRow(
            name,
            kinds.Count switch { 0 => SaleKind.UnknownBasis, 1 => kinds[0], _ => SaleKind.Mixed },
            sales.Sum(result => result.Sale.Quantity),
            sales.Sum(result => result.Revenue),
            withProfit.Count > 0 ? withProfit.Sum(result => result.Cost!.Value) : null,
            sales.Sum(result => (result.Tax ?? 0m) + result.ListingFee),
            profit,
            withProfit.Count > 0 && withProfit.Count < sales.Count)
        {
            MarkupPercent = PaidMarkup(withProfit),
            TradeProfit = TradedProfit(withProfit),
            TradeMarkupPercent = TradedMarkup(withProfit),
            NothingAcquired = NeverPaidFor(sales),
        };
    }

    private static List<TradeSaleRow> SalesByTime(List<TradeResult> sales, Func<int, string> nameOf, Func<int, IncomeCategory?> goodsOf, Dictionary<string, string> characterNames)
    {
        return sales
            .OrderByDescending(result => result.Sale.Date)
            .ThenByDescending(result => result.Sale.TransactionId)
            .Select(result => new TradeSaleRow(
                result.Sale.Date,
                characterNames.GetValueOrDefault(result.Sale.OwnerCharacterId.ToString(CultureInfo.InvariantCulture), result.Sale.OwnerCharacterId.ToString(CultureInfo.InvariantCulture)),
                nameOf(result.Sale.TypeId),
                result.Kind,
                result.Sale.Quantity,
                result.Profit is null ? null : result.Cost,
                result.Revenue,
                (result.Tax ?? 0m) + result.ListingFee,
                result.Profit)
            {
                NothingAcquired = NeverPaidFor([result]),
                GoodsKind = goodsOf(result.Sale.TypeId),
            })
            .ToList();
    }

    // Only purchased units are trading; an item sold only from other origins has no trading profit.
    private static decimal? TradedProfit(List<TradeResult> withProfit)
    {
        var traded = withProfit.Where(result => result.Cover is { PurchasedQuantity: > 0 }).ToList();

        return traded.Count > 0 ? traded.Sum(result => result.TradeProfit!.Value) : null;
    }

    private static decimal? TradedMarkup(List<TradeResult> withProfit)
    {
        var traded = withProfit.Where(result => result.Cover is { PurchasedQuantity: > 0 }).ToList();
        var cost = traded.Sum(result => result.Cover!.CostFrom(LotOrigin.MarketPurchase)!.Value + result.Cover.CostFrom(LotOrigin.ContractPurchase)!.Value);

        return cost > 0m ? traded.Sum(result => result.TradeProfit!.Value) / cost * 100m : null;
    }

    // Units of other origins earn their whole net price; left in, they would inflate the markup of the paid ones.
    private static decimal? PaidMarkup(List<TradeResult> withProfit)
    {
        var cost = withProfit.Sum(result => result.Cost!.Value);
        var paidProfit = withProfit.Sum(result => result.Profit!.Value - result.ProfitFromOpeningStock!.Value - result.DropProceeds!.Value - result.ProductionProceeds!.Value);

        return cost > 0m ? paidProfit / cost * 100m : null;
    }

    private static readonly LotOrigin[] Acquired = [LotOrigin.MarketPurchase, LotOrigin.ContractPurchase, LotOrigin.Industry, LotOrigin.LoyaltyStore];

    // Opening stock, drops and own production were never paid for. A sale whose origin is unknown may have been bought.
    private static bool NeverPaidFor(IReadOnlyList<TradeResult> sales)
    {
        return sales.All(result => result.Cover is not null)
            && sales.Sum(result => Acquired.Sum(result.Cover!.QuantityFrom)) == 0;
    }

    private TradingCapital Capital(TradingLedger ledger, List<string> characterIds)
    {
        var owned = CurrentHoldings.Of(stores, characterIds);
        var goods = Holdings.Trim(ledger.UnusedLots, owned)
            .Where(lot => lot.Origin is LotOrigin.MarketPurchase or LotOrigin.ContractPurchase && lot.UnitCost is not null)
            .Sum(lot => lot.UnitCost!.Value * lot.Quantity);

        return new TradingCapital(CurrentHoldings.BuyEscrow(stores, characterIds), goods);
    }

    // Broker fees not tied to one sale (order changes, unmatched listings) and GM refunds of them, at their booking time.
    private static List<BrokerFee> RunningFeesOf(TradingLedger ledger, ReportingPeriod period)
    {
        return ledger.BrokerFees
            .Concat(ledger.FeeRefunds.Select(refund => new BrokerFee(refund.At, refund.Amount)))
            .Where(fee => period.Contains(fee.At))
            .ToList();
    }

    // Each sale at its own transaction time, not at the time of the sync that read it.
    private List<TradeSlot> Slots(List<TradeResult> sales, List<BrokerFee> runningFees, BucketSize size)
    {
        var zone = clock.LocalTimeZone;
        var traded = sales
            .Where(result => result.TradeProfit is not null)
            .Select(result => (Start: TimeBuckets.StartOf(result.Sale.Date, size, zone), Tax: result.TradePart(result.Tax!.Value), Fee: result.TradePart(result.ListingFee), Profit: result.TradeProfit!.Value))
            .Select(sale => new TradeSlot(sale.Start, sale.Profit - sale.Tax - sale.Fee, sale.Tax, sale.Fee));
        var running = runningFees.Select(fee => new TradeSlot(TimeBuckets.StartOf(fee.At, size, zone), 0m, 0m, fee.Amount));

        return traded.Concat(running)
            .GroupBy(slot => slot.Start)
            .Select(group => new TradeSlot(group.Key, group.Sum(slot => slot.Margin), group.Sum(slot => slot.SalesTax), group.Sum(slot => slot.BrokerFees)))
            .OrderBy(slot => slot.Start)
            .ToList();
    }
}
