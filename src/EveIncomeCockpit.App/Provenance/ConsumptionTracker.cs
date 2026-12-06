using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Runs FIFO with the recorded used-up units of watched types (gate keys, filaments) and records new ones: bought or
/// owned units FIFO still counts that no character holds today, in assets or sell orders. A new record is dated at the
/// newest asset scan, the first moment the loss was visible; older records keep their day.
/// </summary>
public sealed class ConsumptionTracker(ProvenanceSources sources)
{
    public FifoResult Allocate(List<Acquisition> lots, List<Disposal> disposals, List<LotTransfer> transfers, IReadOnlyList<CharacterQuantities> openingScans)
    {
        ArgumentNullException.ThrowIfNull(openingScans);

        if (sources.Consumed is not { } store)
        {
            return FifoLedger.Allocate(lots, disposals, transfers);
        }

        var fifo = FifoLedger.Allocate(lots, [.. disposals, .. store.All()], transfers);
        var characterIds = openingScans.Select(scan => scan.CharacterId).ToList();
        var detectedAt = characterIds.Select(id => sources.Assets.Assets.LatestScan(id)?.ObservedAt).Max();
        var types = sources.Assets.Types.All();
        var found = Consumption.Find(fifo.Remaining, CurrentHoldings.Of(sources.Assets, characterIds),
            typeId => ConsumableGoods.CostCategoryOf(types.GetValueOrDefault(typeId)) is not null);

        if (found.Count == 0 || detectedAt is not { } at)
        {
            return fifo;
        }

        store.Add(found, at);

        return FifoLedger.Allocate(lots, [.. disposals, .. store.All()], transfers);
    }
}
