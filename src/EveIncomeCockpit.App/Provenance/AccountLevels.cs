using System.Globalization;

using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Builds the account levels of item types across all characters and finds the unexplained rises of watched types
/// (rare modules, implants) among them; for the trading characters alone it builds the levels of every type they hold.
/// </summary>
public sealed class AccountLevels(ProvenanceSources sources)
{
    public static IReadOnlyList<DropCandidate> Find(IEnumerable<AccountLevel> watchedLevels)
    {
        return watchedLevels
            .SelectMany(level => DropDetection.Find(level.TypeId, level.Points, level.Flows))
            .OrderByDescending(candidate => candidate.FirstSeen)
            .ToList();
    }

    /// <summary>The level of each given type, read from every asset scan in one pass.</summary>
    public IReadOnlyList<AccountLevel> Levels(
        IReadOnlyCollection<int> typeIds, IReadOnlyList<CharacterQuantities> openingScans, List<Acquisition> purchases, List<Disposal> sales, OpeningEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(typeIds);
        ArgumentNullException.ThrowIfNull(openingScans);
        ArgumentNullException.ThrowIfNull(purchases);
        ArgumentNullException.ThrowIfNull(sales);
        ArgumentNullException.ThrowIfNull(evidence);

        var listedAtOpening = SoldFromOrdersListedAtOpening(openingScans, evidence);
        var assetSales = sales.Where(sale => !listedAtOpening.Contains(sale.SaleId)).ToList();

        var series = sources.Scans.TrackedQuantities(typeIds);

        return typeIds
            .Select(typeId => new AccountLevel(typeId, AccountPoints(series, typeId), Flows(typeId, openingScans, purchases, assetSales)))
            .ToList();
    }

    /// <summary>
    /// The level of each given type across the trading characters alone: their own lots and sales, and what moved
    /// between them and other characters, are its flows. A rise there is something a trader got without a purchase.
    /// </summary>
    public IReadOnlyList<AccountLevel> TradingLevels(IReadOnlyCollection<int> typeIds, TradingFlows trading, IReadOnlyList<CharacterQuantities> openingScans, OpeningEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(typeIds);
        ArgumentNullException.ThrowIfNull(trading);
        ArgumentNullException.ThrowIfNull(openingScans);
        ArgumentNullException.ThrowIfNull(evidence);

        var listedAtOpening = SoldFromOrdersListedAtOpening(openingScans, evidence);
        var series = sources.Scans.TrackedQuantities(typeIds).Where(entry => trading.IsTrader(entry.CharacterId)).ToList();
        var flows = trading.Flows(openingScans, listedAtOpening);

        return typeIds.Select(typeId => new AccountLevel(typeId, AccountPoints(series, typeId), flows[typeId].ToList())).ToList();
    }

    // The account total at every measurement: each character contributes its latest quantity up to then.
    private static List<QuantityPoint> AccountPoints(IReadOnlyList<CharacterQuantities> series, int typeId)
    {
        var latest = new Dictionary<string, (long Quantity, DateTimeOffset At)>(StringComparer.Ordinal);
        var points = new List<QuantityPoint>();

        foreach (var measurement in series.OrderBy(entry => entry.At))
        {
            latest[measurement.CharacterId] = (measurement.ByType.GetValueOrDefault(typeId), measurement.At);
            var holders = latest.Values.Where(entry => entry.Quantity > 0).ToList();

            points.Add(new QuantityPoint(measurement.At, latest.Values.Sum(entry => entry.Quantity))
            {
                HoldersMeasuredSince = holders.Count > 0 ? holders.Min(entry => entry.At) : null,
            });
        }

        return points;
    }

    // Units listed in a sell order at the first scan are in no asset scan, so selling them never lowers the assets.
    // Counting such a sale as a flow would lift the corrected level and look like a drop (seen with a trader's stock).
    private static HashSet<string> SoldFromOrdersListedAtOpening(IReadOnlyList<CharacterQuantities> openingScans, OpeningEvidence evidence)
    {
        var scanOf = openingScans.ToDictionary(scan => long.Parse(scan.CharacterId, CultureInfo.InvariantCulture), scan => scan.At);

        return evidence.Transactions
            .Where(row => !row.IsBuy && scanOf.TryGetValue(row.OwnerCharacterId, out var scanned) && row.Date >= scanned
                && evidence.OrderPlacedByTransaction.TryGetValue((row.OwnerCharacterId, row.TransactionId), out var placed) && placed < scanned)
            .Select(ProvenanceLedger.MarketSaleId)
            .ToHashSet(StringComparer.Ordinal);
    }

    // A character's opening quantity enters as a flow, so connecting another character is never a rise.
    private static List<QuantityFlow> Flows(int typeId, IReadOnlyList<CharacterQuantities> openingScans, List<Acquisition> purchases, List<Disposal> sales)
    {
        return openingScans.Select(scan => new QuantityFlow(scan.At, scan.ByType.GetValueOrDefault(typeId)))
            .Concat(purchases.Where(lot => lot.TypeId == typeId).Select(lot => new QuantityFlow(lot.At, lot.Quantity)))
            .Concat(sales.Where(sale => sale.TypeId == typeId).Select(sale => new QuantityFlow(sale.At, -sale.Quantity)))
            .ToList();
    }
}
