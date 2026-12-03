using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Looks for unexplained rises of watched item types (rare modules, implants) across all characters.
/// </summary>
public sealed class DropFinder(ProvenanceSources sources)
{
    public IReadOnlyList<DropCandidate> Find(IReadOnlyList<CharacterQuantities> openingScans, List<Acquisition> purchases, List<Disposal> sales)
    {
        ArgumentNullException.ThrowIfNull(openingScans);
        ArgumentNullException.ThrowIfNull(purchases);
        ArgumentNullException.ThrowIfNull(sales);

        var known = sources.Assets.Types.All();
        var watched = known.Values.Where(DropTracking.IsTracked).Select(type => type.TypeId).ToHashSet();
        var series = sources.Scans.TrackedQuantities(watched);

        return watched
            .SelectMany(typeId => DropDetection.Find(typeId, AccountPoints(series, typeId), Flows(typeId, openingScans, purchases, sales)))
            .OrderByDescending(candidate => candidate.FirstSeen)
            .ToList();
    }

    // The account total at every measurement: each character contributes its latest quantity up to then.
    private static List<QuantityPoint> AccountPoints(IReadOnlyList<CharacterQuantities> series, int typeId)
    {
        var latest = new Dictionary<string, long>(StringComparer.Ordinal);
        var points = new List<QuantityPoint>();

        foreach (var measurement in series.OrderBy(entry => entry.At))
        {
            latest[measurement.CharacterId] = measurement.ByType.GetValueOrDefault(typeId);
            points.Add(new QuantityPoint(measurement.At, latest.Values.Sum()));
        }

        return points;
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
