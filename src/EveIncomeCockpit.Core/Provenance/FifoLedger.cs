namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// First in, first out: each sale uses the oldest lots of its item type that came in before it and that its pool
/// may use (shared lots, or purchases of the seller's pool). A later purchase never finances an earlier sale.
/// Lots known to be held by another character come last: goods mostly leave through whoever holds them, so a trader's
/// sale does not use up the modules fitted to an alt's ship while the trader's own purchases are still there.
/// What no lot covers stays uncovered: goods that came in after the history started without any receipt.
/// Transfers between own characters move purchased lots into the receiver's pool at the moment of the transfer.
/// Industry materials use bought lots before free ones, so a job never runs on free stock while bought units wait.
/// </summary>
public static class FifoLedger
{
    public static FifoResult Allocate(
        IEnumerable<Acquisition> acquisitions, IEnumerable<Disposal> disposals, IEnumerable<LotTransfer>? transfers = null)
    {
        ArgumentNullException.ThrowIfNull(acquisitions);
        ArgumentNullException.ThrowIfNull(disposals);

        var lotsByType = acquisitions
            .OrderBy(lot => lot.At).ThenBy(lot => lot.SourceId, StringComparer.Ordinal)
            .GroupBy(lot => lot.TypeId)
            .ToDictionary(group => group.Key, group => group.Select(lot => new OpenLot(lot)).ToList());
        var covers = new List<DisposalCover>();
        var coverById = new Dictionary<string, DisposalCover>(StringComparer.Ordinal);

        foreach (var step in Steps(disposals, transfers ?? []))
        {
            var lots = LotsOf(lotsByType, step.TypeId);

            if (step.Sale is { } sale)
            {
                var cover = Cover(sale, lots, coverById);
                covers.Add(cover);
                coverById[sale.SaleId] = cover;
            }
            else
            {
                Move(step.Transfer!, lots, coverById);
            }
        }

        var remaining = lotsByType.Values.SelectMany(lots => lots)
            .Where(lot => lot.Left > 0)
            .Select(lot => lot.Priced(coverById) with { Quantity = lot.Left })
            .ToList();

        return new FifoResult(covers, remaining);
    }

    // Sales and transfers in time order; at the same moment a transfer comes first, so the receiver can sell it.
    private static IEnumerable<Step> Steps(IEnumerable<Disposal> disposals, IEnumerable<LotTransfer> transfers)
    {
        return disposals.Select(sale => new Step(sale.At, 1, sale.SaleId, sale.TypeId, sale, null))
            .Concat(transfers.Select(transfer => new Step(transfer.At, 0, transfer.TransferId, transfer.TypeId, null, transfer)))
            .OrderBy(step => step.At).ThenBy(step => step.Order).ThenBy(step => step.Id, StringComparer.Ordinal);
    }

    private static List<OpenLot> LotsOf(Dictionary<int, List<OpenLot>> lotsByType, int typeId)
    {
        if (!lotsByType.TryGetValue(typeId, out var lots))
        {
            lots = [];
            lotsByType[typeId] = lots;
        }

        return lots;
    }

    private static DisposalCover Cover(Disposal sale, List<OpenLot> lots, Dictionary<string, DisposalCover> coverById)
    {
        bool Usable(Acquisition lot) => lot.Pool == LotPools.Shared || lot.Pool == sale.Pool;
        bool HeldElsewhere(Acquisition lot) => sale.Seller is { } seller && lot.Holder is { } holder && holder != seller;

        bool Wanted(Acquisition lot) => !sale.BoughtFirst || !IsFree(lot.Origin);

        var own = Take(lots, sale.Quantity, sale.At, lot => Usable(lot) && Wanted(lot) && !HeldElsewhere(lot), coverById, out var rest);
        var others = Take(lots, rest, sale.At, lot => Usable(lot) && Wanted(lot), coverById, out var free);
        var ownFree = Take(lots, free, sale.At, lot => Usable(lot) && !HeldElsewhere(lot), coverById, out var restFree);
        var othersFree = Take(lots, restFree, sale.At, Usable, coverById, out var needed);
        var uses = own.Concat(others).Concat(ownFree).Concat(othersFree).Select(use => use.Use).ToList();

        return new DisposalCover(sale, uses, needed);
    }

    private static bool IsFree(LotOrigin origin)
    {
        return origin is LotOrigin.OpeningStock or LotOrigin.Mining or LotOrigin.Drop;
    }

    // Only purchased lots of the giver move; shared lots are usable by the receiver anyway.
    private static void Move(LotTransfer transfer, List<OpenLot> lots, Dictionary<string, DisposalCover> coverById)
    {
        var uses = Take(lots, transfer.Quantity, transfer.At, lot => lot.Pool == transfer.FromPool, coverById, out _);

        foreach (var (lot, use) in uses)
        {
            var moved = lot with { SourceId = lot.SourceId + ">" + transfer.TransferId, Quantity = use.Quantity, At = transfer.At, Pool = transfer.ToPool, Holder = null };
            var position = lots.FindLastIndex(open => open.Lot.At <= transfer.At) + 1;
            lots.Insert(position, new OpenLot(moved));
        }
    }

    private static List<(Acquisition Lot, LotUse Use)> Take(List<OpenLot> lots, long quantity, DateTimeOffset at, Func<Acquisition, bool> usable, Dictionary<string, DisposalCover> coverById, out long needed)
    {
        needed = quantity;
        var uses = new List<(Acquisition, LotUse)>();

        foreach (var lot in lots.Where(lot => lot.Left > 0 && lot.Lot.At <= at && usable(lot.Lot)).ToList())
        {
            if (needed == 0)
            {
                break;
            }

            var priced = lot.Priced(coverById);
            var taken = Math.Min(needed, lot.Left);
            lot.Left -= taken;
            needed -= taken;
            uses.Add((priced, new LotUse(priced.SourceId, priced.Origin, taken, priced.UnitCost)));
        }

        return uses;
    }

    private sealed record Step(DateTimeOffset At, int Order, string Id, int TypeId, Disposal? Sale, LotTransfer? Transfer);

    private sealed class OpenLot(Acquisition lot)
    {
        public Acquisition Lot { get; private set; } = lot;

        public long Left { get; set; } = lot.Quantity;

        // An industry lot is priced when first used: its job's materials were consumed at the job start, before delivery.
        public Acquisition Priced(IReadOnlyDictionary<string, DisposalCover> coverById)
        {
            if (Lot.Production is { } production)
            {
                Lot = Lot with { UnitCost = production.Total(coverById) / Lot.Quantity, Production = null };
            }

            return Lot;
        }
    }
}
