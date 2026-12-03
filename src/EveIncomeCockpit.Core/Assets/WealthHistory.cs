namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The wealth time series over all characters, one point per local hour or day. A point sums the last
/// observation of every character observed up to the end of its hour or day; nothing is invented for times
/// before a character's first snapshot, and the point sits at the last real measurement inside it. A point
/// is unknown if one of those observations is incomplete. An hour or day without any measurement is not
/// filled in: the next point is marked, so the chart draws a dashed "no measurement" line instead of a trend.
/// </summary>
public static class WealthHistory
{
    /// <summary>
    /// <paramref name="atStart"/> holds each character's last snapshot before the period. It is carried into the
    /// first points, so a character measured before the period counts from the start instead of joining later.
    /// </summary>
    public static IReadOnlyList<WealthPoint> Build(
        IEnumerable<WealthSnapshot> atStart,
        IEnumerable<WealthSnapshot> snapshots,
        HistoryResolution resolution,
        TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(atStart);
        ArgumentNullException.ThrowIfNull(snapshots);
        ArgumentNullException.ThrowIfNull(zone);

        var latest = atStart.ToDictionary(snapshot => snapshot.CharacterId, StringComparer.Ordinal);
        var points = new List<WealthPoint>();
        DateTimeOffset? previousBucket = null;

        foreach (var bucket in snapshots.OrderBy(snapshot => snapshot.ObservedAt).GroupBy(snapshot => BucketStart(snapshot.ObservedAt, resolution, zone)))
        {
            foreach (var snapshot in bucket)
            {
                latest[snapshot.CharacterId] = snapshot;
            }

            var total = WealthTotal.Combine(latest.Values.ToList());
            var gapBefore = previousBucket is { } previous && !AreNeighbours(previous, bucket.Key, resolution, zone);
            points.Add(new WealthPoint(bucket.Last().ObservedAt, total.Secured, total.Pending, gapBefore));
            previousBucket = bucket.Key;
        }

        return points;
    }

    private static DateTimeOffset BucketStart(DateTimeOffset time, HistoryResolution resolution, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(time, zone);
        var start = resolution == HistoryResolution.Hourly
            ? new DateTime(local.Year, local.Month, local.Day, local.Hour, 0, 0)
            : local.Date;

        return new DateTimeOffset(start, zone.GetUtcOffset(start));
    }

    // Hours are compared as real elapsed time, so the extra or missing hour of a daylight saving switch is
    // no gap; days are compared as calendar days.
    private static bool AreNeighbours(DateTimeOffset previous, DateTimeOffset current, HistoryResolution resolution, TimeZoneInfo zone)
    {
        if (resolution == HistoryResolution.Hourly)
        {
            return current - previous <= TimeSpan.FromHours(1);
        }

        var previousDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(previous, zone).DateTime);
        var currentDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(current, zone).DateTime);

        return currentDay.DayNumber - previousDay.DayNumber <= 1;
    }
}
