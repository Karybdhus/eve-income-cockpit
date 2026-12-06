namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Finds units of watched types that FIFO still counts as owned but that the account no longer holds: they were used
/// up. Like <see cref="Holdings.Trim"/>, the oldest lots go first; each pool gets its own share, so the used-up units
/// are charged to the lots they really came from.
/// </summary>
public static class Consumption
{
    public static IReadOnlyList<ConsumedUnits> Find(IReadOnlyList<Acquisition> remaining, IReadOnlyDictionary<int, long> ownedToday, Func<int, bool> isWatched)
    {
        ArgumentNullException.ThrowIfNull(remaining);
        ArgumentNullException.ThrowIfNull(ownedToday);
        ArgumentNullException.ThrowIfNull(isWatched);

        var watched = remaining.Where(lot => isWatched(lot.TypeId)).ToList();
        var kept = Holdings.Trim(watched, ownedToday).ToDictionary(lot => lot.SourceId, lot => lot.Quantity, StringComparer.Ordinal);

        return watched
            .Select(lot => (lot.TypeId, lot.Pool, Gone: lot.Quantity - kept.GetValueOrDefault(lot.SourceId)))
            .Where(item => item.Gone > 0)
            .GroupBy(item => (item.TypeId, item.Pool))
            .Select(group => new ConsumedUnits(group.Key.TypeId, group.Key.Pool, group.Sum(item => item.Gone)))
            .ToList();
    }
}

/// <summary>Units of one type from one pool's lots that were used up.</summary>
public sealed record ConsumedUnits(int TypeId, string Pool, long Quantity);
