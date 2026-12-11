namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Finds unexplained increases of a watched item type. The account quantity is corrected by all proven
/// flows (purchases added back out, sales added back in), so listing, moving, contracting and fitting only
/// dip it. Only a rise above every earlier corrected level counts, and only once it held at every measurement
/// until each character that showed units at the rise was measured again; the very first measurement is the
/// opening level. An item moved between two characters that are scanned at different moments shows up on both for
/// a while, so such a spike never becomes a drop (seen 2026-12-11 after a day without sync). A rise not yet
/// re-measured waits for the next sync.
/// </summary>
public static class DropDetection
{
    public static IReadOnlyList<DropCandidate> Find(int typeId, IReadOnlyList<QuantityPoint> points, IReadOnlyList<QuantityFlow> flows)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(flows);

        var ordered = points.OrderBy(point => point.At).ToList();
        var corrected = ordered.Select(point => point.Quantity - flows.Where(flow => flow.At <= point.At).Sum(flow => flow.Quantity)).ToList();
        var candidates = new List<DropCandidate>();

        if (corrected.Count == 0)
        {
            return candidates;
        }

        var highest = corrected[0];

        for (var index = 1; index < corrected.Count - 1; index++)
        {
            var held = HeldAfter(ordered, corrected, index);

            if (held is { } level && level > highest)
            {
                candidates.Add(new DropCandidate(typeId, level - highest, ordered[index].At));
                highest = level;
            }
        }

        return candidates;
    }

    // The lowest corrected level from the rise until every holder was measured after it; null while one was not yet.
    private static long? HeldAfter(List<QuantityPoint> ordered, List<long> corrected, int rise)
    {
        var held = corrected[rise];

        for (var index = rise + 1; index < ordered.Count; index++)
        {
            held = Math.Min(held, corrected[index]);

            if (ordered[index].HoldersMeasuredSince is not { } oldest || oldest >= ordered[rise].At)
            {
                return held;
            }
        }

        return null;
    }
}
