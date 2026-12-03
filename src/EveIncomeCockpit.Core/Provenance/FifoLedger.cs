namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// First in, first out over all of the user's characters as one whole: each sale uses the oldest lots of its
/// item type that came in before it. A later purchase never finances an earlier sale; what no lot covers stays
/// uncovered instead of becoming free.
/// </summary>
public static class FifoLedger
{
    public static FifoResult Allocate(IEnumerable<Acquisition> acquisitions, IEnumerable<Disposal> disposals)
    {
        ArgumentNullException.ThrowIfNull(acquisitions);
        ArgumentNullException.ThrowIfNull(disposals);

        var lotsByType = acquisitions
            .OrderBy(lot => lot.At).ThenBy(lot => lot.SourceId, StringComparer.Ordinal)
            .GroupBy(lot => lot.TypeId)
            .ToDictionary(group => group.Key, group => group.Select(lot => new OpenLot(lot)).ToList());

        var covers = disposals
            .OrderBy(sale => sale.At).ThenBy(sale => sale.SaleId, StringComparer.Ordinal)
            .Select(sale => Cover(sale, lotsByType.GetValueOrDefault(sale.TypeId) ?? []))
            .ToList();

        var remaining = lotsByType.Values.SelectMany(lots => lots)
            .Where(lot => lot.Left > 0)
            .Select(lot => lot.Lot with { Quantity = lot.Left })
            .ToList();

        return new FifoResult(covers, remaining);
    }

    private static DisposalCover Cover(Disposal sale, List<OpenLot> lots)
    {
        var needed = sale.Quantity;
        var uses = new List<LotUse>();

        foreach (var lot in lots.Where(lot => lot.Left > 0 && lot.Lot.At <= sale.At))
        {
            if (needed == 0)
            {
                break;
            }

            var taken = Math.Min(needed, lot.Left);
            lot.Left -= taken;
            needed -= taken;
            uses.Add(new LotUse(lot.Lot.SourceId, lot.Lot.Origin, taken, lot.Lot.UnitCost));
        }

        return new DisposalCover(sale, uses, needed);
    }

    private sealed class OpenLot(Acquisition lot)
    {
        public Acquisition Lot { get; } = lot;

        public long Left { get; set; } = lot.Quantity;
    }
}
