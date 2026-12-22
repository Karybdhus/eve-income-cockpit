using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Runs FIFO with the recorded used-up units of watched types (gate keys, filaments) and records new ones: bought or
/// owned units FIFO still counts that no character holds today, in assets or sell orders. A new record is dated at the
/// newest asset scan, the first moment the loss was visible; older records keep their day. Units already missing at the
/// first scan were used before tracking started: their loot is opening stock, so they are recorded apart and cost no
/// period anything.
/// Records are written only when the gate allows it, and only for pools whose characters all have an asset scan: a
/// character without one holds nothing as far as the scans know, so its units would all look used up.
/// </summary>
public sealed class ConsumptionTracker(ProvenanceSources sources)
{
    public FifoResult Allocate(
        List<Acquisition> lots,
        List<Disposal> disposals,
        List<LotTransfer> transfers,
        IReadOnlyList<CharacterQuantities> openingScans,
        IReadOnlyDictionary<int, long> ownedAtOpening)
    {
        ArgumentNullException.ThrowIfNull(openingScans);

        if (sources.Consumed is not { } store)
        {
            return FifoLedger.Allocate(lots, disposals, transfers);
        }

        var characterIds = openingScans.Select(scan => scan.CharacterId).ToList();

        if (sources.ConsumptionGate is { } gate && !gate.MayRecord(characterIds))
        {
            return FifoLedger.Allocate(lots, [.. disposals, .. store.All()], transfers);
        }

        var types = sources.Assets.Types.All();
        var scannedPools = ScannedPools(characterIds);
        bool IsWatched(int typeId) => ConsumableGoods.CostCategoryOf(types.GetValueOrDefault(typeId)) is not null;

        RecordUsedBeforeTracking(store, lots, disposals, transfers, openingScans, ownedAtOpening, IsWatched);

        var fifo = FifoLedger.Allocate(lots, [.. disposals, .. store.All()], transfers);
        var detectedAt = characterIds.Select(id => sources.Assets.Assets.LatestScan(id)?.ObservedAt).Max();
        var found = Consumption.Find(fifo.Remaining.Where(lot => scannedPools.Contains(lot.Pool)).ToList(), CurrentHoldings.Of(sources.Assets, characterIds), IsWatched);

        if (found.Count == 0 || detectedAt is not { } at)
        {
            return fifo;
        }

        store.Add(found, at);

        return FifoLedger.Allocate(lots, [.. disposals, .. store.All()], transfers);
    }

    // The trading pool counts only once every trader has a scan; shared lots came from scans in the first place.
    private HashSet<string> ScannedPools(IReadOnlyCollection<string> characterIds)
    {
        var scanned = characterIds.Select(id => long.Parse(id, System.Globalization.CultureInfo.InvariantCulture)).ToHashSet();
        var traders = sources.Traders.All();
        var pools = new LotPools(traders);
        var result = scanned.Where(id => !traders.Contains(id)).Select(pools.Of).Append(LotPools.Shared).ToHashSet(StringComparer.Ordinal);

        if (traders.Count > 0 && traders.All(scanned.Contains))
        {
            result.Add(pools.Of(traders.First()));
        }

        return result;
    }

    // FIFO as it stood at the first scan, compared with what that scan held. The earliest first scan is used, so a
    // character added later can only make fewer units count as used before tracking.
    private static void RecordUsedBeforeTracking(
        ConsumedGoodsStore store,
        List<Acquisition> lots,
        List<Disposal> disposals,
        List<LotTransfer> transfers,
        IReadOnlyList<CharacterQuantities> openingScans,
        IReadOnlyDictionary<int, long> ownedAtOpening,
        Func<int, bool> isWatched)
    {
        if (openingScans.Count == 0)
        {
            return;
        }

        var openedAt = openingScans.Min(scan => scan.At);
        var atOpening = FifoLedger.Allocate(
            lots.Where(lot => lot.At <= openedAt),
            disposals.Concat(store.All()).Where(disposal => disposal.At <= openedAt),
            transfers.Where(transfer => transfer.At <= openedAt));
        var found = Consumption.Find(atOpening.Remaining, ownedAtOpening, isWatched);

        if (found.Count > 0)
        {
            store.Add(found, openedAt, beforeTracking: true);
        }
    }
}
