using System.Globalization;

using EveIncomeCockpit.App.Provenance;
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
        var known = stores.Types.All();

        string NameOf(int typeId) => known.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : typeId.ToString(CultureInfo.InvariantCulture);

        var items = sales
            .GroupBy(result => result.Sale.TypeId)
            .Select(group => Row(NameOf(group.Key), group.ToList()))
            .OrderByDescending(row => row.Revenue)
            .ToList();

        return new TradingReportResult(
            items,
            ledger.BalanceOf(period),
            Capital(ledger, chosen.Select(character => character.CharacterId).ToList()),
            Days(sales),
            sales.Sum(result => (result.Cover?.CostFrom(LotOrigin.MarketPurchase) ?? 0m) + (result.Cover?.CostFrom(LotOrigin.ContractPurchase) ?? 0m)))
        {
            Sales = SalesByTime(sales, NameOf, chosen.ToDictionary(character => character.CharacterId, character => character.Name)),
        };
    }

    private static TradeItemRow Row(string name, List<TradeResult> sales)
    {
        var withProfit = sales.Where(result => result.Profit is not null).ToList();
        var profit = withProfit.Count > 0 ? withProfit.Sum(result => result.Profit!.Value) : (decimal?)null;
        var coveredRevenue = withProfit.Sum(result => result.Revenue);
        // Sales without a basis only make the profit partial; they do not turn a trade item into a mixed one.
        var kinds = sales.Select(result => result.Kind).Where(kind => kind != SaleKind.UnknownBasis).Distinct().ToList();

        return new TradeItemRow(
            name,
            kinds.Count switch { 0 => SaleKind.UnknownBasis, 1 => kinds[0], _ => SaleKind.Mixed },
            sales.Sum(result => result.Sale.Quantity),
            sales.Sum(result => result.Revenue),
            AverageAcquisitionCost(sales),
            sales.Sum(result => (result.Tax ?? 0m) + result.ListingFee),
            profit,
            withProfit.Count > 0 && withProfit.Count < sales.Count)
        {
            MarginPercent = profit is { } value && coveredRevenue > 0m ? value / coveredRevenue * 100m : null,
            TradeProfit = TradedProfit(withProfit),
            TradeMarginPercent = TradedMargin(withProfit),
            NothingAcquired = AcquiredUnits(sales) == 0,
        };
    }

    private static List<TradeSaleRow> SalesByTime(List<TradeResult> sales, Func<int, string> nameOf, Dictionary<string, string> characterNames)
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
                result.Sale.UnitPrice,
                result.Revenue,
                (result.Tax ?? 0m) + result.ListingFee,
                result.Profit))
            .ToList();
    }

    // Only purchased units are trading; an item sold only from other origins has no trading profit.
    private static decimal? TradedProfit(List<TradeResult> withProfit)
    {
        var traded = withProfit.Where(result => result.Cover is { PurchasedQuantity: > 0 }).ToList();

        return traded.Count > 0 ? traded.Sum(result => result.TradeProfit!.Value) : null;
    }

    private static decimal? TradedMargin(List<TradeResult> withProfit)
    {
        var traded = withProfit.Where(result => result.Cover is { PurchasedQuantity: > 0 }).ToList();
        var revenue = traded.Sum(result => result.TradeRevenue);

        return revenue > 0m ? traded.Sum(result => result.TradeProfit!.Value) / revenue * 100m : null;
    }

    private static readonly LotOrigin[] Acquired = [LotOrigin.MarketPurchase, LotOrigin.ContractPurchase, LotOrigin.Industry];

    // Per bought or built unit: opening stock, drops and own production have no price paid to average.
    private static decimal? AverageAcquisitionCost(List<TradeResult> sales)
    {
        var covers = sales.Select(result => result.Cover).OfType<DisposalCover>().ToList();
        var units = AcquiredUnits(sales);
        var costs = covers.SelectMany(cover => Acquired.Select(cover.CostFrom)).ToList();

        if (units == 0 || costs.Exists(cost => cost is null))
        {
            return null;
        }

        return costs.Sum(cost => cost!.Value) / units;
    }

    private static long AcquiredUnits(List<TradeResult> sales)
    {
        return sales.Select(result => result.Cover).OfType<DisposalCover>().Sum(cover => Acquired.Sum(cover.QuantityFrom));
    }

    private TradingCapital Capital(TradingLedger ledger, List<string> characterIds)
    {
        var owned = CurrentHoldings.Of(stores, characterIds);
        var goods = Holdings.Trim(ledger.UnusedLots, owned)
            .Where(lot => lot.Origin is LotOrigin.MarketPurchase or LotOrigin.ContractPurchase && lot.UnitCost is not null)
            .Sum(lot => lot.UnitCost!.Value * lot.Quantity);

        return new TradingCapital(CurrentHoldings.BuyEscrow(stores, characterIds), goods);
    }

    private List<TradeDay> Days(List<TradeResult> sales)
    {
        return sales
            .GroupBy(result => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(result.Sale.Date, clock.LocalTimeZone).Date))
            .Select(group => new TradeDay(group.Key, group.Sum(result => result.Revenue), group.Sum(result => result.TradeProfit ?? 0m)))
            .OrderBy(day => day.Day)
            .ToList();
    }
}
