using System.Globalization;

using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// The proven flows across the border of the trading characters: their opening stock, the lots and sales of the
/// trading pool, and transfers into and out of it (internal contracts, direct trades between own characters).
/// </summary>
public sealed class TradingFlows(IReadOnlySet<long> traders, string tradingPool, IEnumerable<Acquisition> lots, IEnumerable<Disposal> sales, IEnumerable<LotTransfer> transfers)
{
    public bool IsTrader(string characterId)
    {
        return traders.Contains(long.Parse(characterId, CultureInfo.InvariantCulture));
    }

    /// <summary>The flows per type; sales from orders listed before the first scan never lowered any scan.</summary>
    public ILookup<int, QuantityFlow> Flows(IReadOnlyList<CharacterQuantities> openingScans, IReadOnlySet<string> listedAtOpening)
    {
        ArgumentNullException.ThrowIfNull(openingScans);
        ArgumentNullException.ThrowIfNull(listedAtOpening);

        var opening = openingScans
            .Where(scan => IsTrader(scan.CharacterId))
            .SelectMany(scan => scan.ByType.Select(pair => (TypeId: pair.Key, Flow: new QuantityFlow(scan.At, pair.Value))));
        var bought = lots.Where(lot => lot.Pool == tradingPool).Select(lot => (lot.TypeId, Flow: new QuantityFlow(lot.At, lot.Quantity)));
        var sold = sales
            .Where(sale => sale.Pool == tradingPool && !listedAtOpening.Contains(sale.SaleId))
            .Select(sale => (sale.TypeId, Flow: new QuantityFlow(sale.At, -sale.Quantity)));
        var movedIn = transfers.Where(transfer => transfer.ToPool == tradingPool).Select(transfer => (transfer.TypeId, Flow: new QuantityFlow(transfer.At, transfer.Quantity)));
        var movedOut = transfers.Where(transfer => transfer.FromPool == tradingPool).Select(transfer => (transfer.TypeId, Flow: new QuantityFlow(transfer.At, -transfer.Quantity)));

        return opening.Concat(bought).Concat(sold).Concat(movedIn).Concat(movedOut).ToLookup(entry => entry.TypeId, entry => entry.Flow);
    }
}
