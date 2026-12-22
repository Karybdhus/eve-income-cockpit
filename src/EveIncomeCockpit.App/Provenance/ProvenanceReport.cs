using System.Globalization;

using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Provenance;
using EveIncomeCockpit.Infrastructure.Trading;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Loads the origin page: what of the opening stock, the purchases and the drops is still owned,
/// what came from own production (industry, mining, planetary goods), what is owned without explanation, and which detected drops the user marked as none. Lots and FIFO
/// cover all characters as one whole, because items move between characters. Once traders are marked, only their
/// stock can be unexplained: what other characters hold beyond every lot they found themselves. Event goods beyond
/// every lot are gifts with any holder.
/// </summary>
public sealed class ProvenanceReport(ProvenanceBook book, CharacterStore characters, AssetModuleStores stores, DropDecisionStore decisions, TradingCharacterStore traders)
{
    private const int ListLength = 10;

    public ProvenanceReportResult Load()
    {
        var chosen = characters.List();
        var own = chosen.Select(character => character.EveId).ToHashSet();
        var ledger = book.Load(own);
        var known = stores.Types.All();
        var prices = stores.Prices.Book();
        var owned = CurrentHoldings.Of(stores, chosen.Select(character => character.CharacterId));
        var found = MayBeFound(owned, HeldOutsideTrading(chosen), typeId => EventGoods.Is(known.GetValueOrDefault(typeId)));
        var kept = Holdings.Trim(ledger.Remaining, owned);

        string NameOf(int typeId) => known.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : typeId.ToString(CultureInfo.InvariantCulture);
        decimal? ValueOf(int typeId, long quantity) => prices.Find(typeId)?.Price * quantity;

        var stock = Stock(kept, owned, found, typeId => PlanetaryGoods.Is(known.GetValueOrDefault(typeId)), NameOf, ValueOf);
        var confirmed = ConfirmedDrops(ledger);

        return new ProvenanceReportResult(
            stock,
            ledger.RejectedDrops.Take(ListLength).Select(drop => new DropRow(drop, NameOf(drop.TypeId), ValueOf(drop.TypeId, drop.Quantity))).ToList(),
            confirmed.Take(ListLength).Select(drop => new DropRow(drop.Candidate, NameOf(drop.Candidate.TypeId), ValueOf(drop.Candidate.TypeId, drop.Candidate.Quantity), drop.Paid)).ToList(),
            DropSales(ledger, NameOf),
            Sum(kept, LotOrigin.OpeningStock, lot => lot.UnitCost * lot.Quantity),
            Sum(kept, LotOrigin.OpeningStock, lot => ValueOf(lot.TypeId, lot.Quantity)),
            Sum(kept, origin => origin is LotOrigin.MarketPurchase or LotOrigin.ContractPurchase, lot => lot.UnitCost * lot.Quantity),
            Sum(kept, origin => origin is LotOrigin.MarketPurchase or LotOrigin.ContractPurchase, lot => ValueOf(lot.TypeId, lot.Quantity)),
            Sum(kept, LotOrigin.Drop, lot => ValueOf(lot.TypeId, lot.Quantity)),
            stock.Count(row => row.Unexplained > 0));
    }

    public void Decide(DropCandidate candidate, bool confirmed)
    {
        decisions.Decide(candidate, confirmed);
    }

    /// <summary>Marks the candidate as bought for the given total, or as a gift with 0.</summary>
    public void SetPrice(DropCandidate candidate, decimal totalPrice)
    {
        decisions.SetPrice(candidate, totalPrice);
    }

    // Units beyond every lot that count as found instead of unexplained: event goods wherever they are, other goods outside trading.
    private static Dictionary<int, long> MayBeFound(Dictionary<int, long> owned, Dictionary<int, long> outsideTrading, Func<int, bool> isEventGoods)
    {
        return owned.ToDictionary(pair => pair.Key, pair => isEventGoods(pair.Key) ? pair.Value : outsideTrading.GetValueOrDefault(pair.Key));
    }

    // Without any trader nothing tells a find from a missing purchase, so every stock keeps its unexplained part.
    private Dictionary<int, long> HeldOutsideTrading(IReadOnlyList<CharacterRecord> chosen)
    {
        var trading = traders.All();

        return trading.Count == 0
            ? []
            : CurrentHoldings.Of(stores, chosen.Where(character => !trading.Contains(character.EveId)).Select(character => character.CharacterId));
    }

    private static List<StockRow> Stock(
        IReadOnlyList<Acquisition> kept,
        Dictionary<int, long> owned,
        Dictionary<int, long> found,
        Func<int, bool> isPlanetary,
        Func<int, string> nameOf,
        Func<int, long, decimal?> valueOf)
    {
        var lotsByType = kept.ToLookup(lot => lot.TypeId);

        return owned
            .Where(pair => pair.Value > 0)
            .Select(pair =>
            {
                var lots = lotsByType[pair.Key].ToList();
                var cost = lots.Count > 0 && lots.TrueForAll(lot => lot.UnitCost is not null) ? lots.Sum(lot => lot.UnitCost!.Value * lot.Quantity) : (decimal?)null;

                var split = StockSplit.Of(lots, pair.Value, isPlanetary(pair.Key), found.GetValueOrDefault(pair.Key));

                return new StockRow(nameOf(pair.Key), split, cost, valueOf(pair.Key, pair.Value));
            })
            .OrderByDescending(row => row.Value ?? -1m)
            .ToList();
    }

    // Drops include those bought in a direct trade, so their origin can still be changed.
    private static List<(DropCandidate Candidate, decimal? Paid)> ConfirmedDrops(ProvenanceLedger ledger)
    {
        return ledger.Lots
            .Where(lot => lot.SourceId.StartsWith(DropLots.Prefix, StringComparison.Ordinal))
            .Select(lot => (new DropCandidate(lot.TypeId, lot.Quantity, lot.At), lot.Origin == LotOrigin.Drop ? null : lot.UnitCost * lot.Quantity))
            .OrderByDescending(drop => drop.Item1.FirstSeen)
            .ToList();
    }

    private static List<DropSaleRow> DropSales(ProvenanceLedger ledger, Func<int, string> nameOf)
    {
        return ledger.MarketSales
            .Select(sale => (Sale: sale, Dropped: ledger.CoverBySale.GetValueOrDefault(ProvenanceLedger.MarketSaleId(sale))?.QuantityFrom(LotOrigin.Drop) ?? 0))
            .Where(entry => entry.Dropped > 0)
            .Select(entry => new DropSaleRow(entry.Sale.Date, nameOf(entry.Sale.TypeId), entry.Dropped, entry.Sale.UnitPrice * entry.Dropped))
            .OrderByDescending(row => row.Revenue)
            .Take(ListLength)
            .ToList();
    }

    private static decimal Sum(IReadOnlyList<Acquisition> lots, LotOrigin origin, Func<Acquisition, decimal?> amount)
    {
        return Sum(lots, candidate => candidate == origin, amount);
    }

    private static decimal Sum(IReadOnlyList<Acquisition> lots, Func<LotOrigin, bool> origin, Func<Acquisition, decimal?> amount)
    {
        return lots.Where(lot => origin(lot.Origin)).Sum(lot => amount(lot) ?? 0m);
    }
}
