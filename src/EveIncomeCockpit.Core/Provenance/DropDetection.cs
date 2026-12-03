namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Finds unexplained increases of a watched item type. The account quantity is corrected by all proven
/// flows (purchases added back out, sales added back in), so listing, moving, contracting and fitting only
/// dip it. Only a rise above every earlier corrected level that holds at the next measurement counts; the
/// very first measurement is the opening level. One-off spikes from characters scanned at different moments
/// therefore never become drops.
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
            var held = Math.Min(corrected[index], corrected[index + 1]);

            if (held > highest)
            {
                candidates.Add(new DropCandidate(typeId, held - highest, ordered[index].At));
                highest = held;
            }
        }

        return candidates;
    }
}
