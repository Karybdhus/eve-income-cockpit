namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// How secured wealth changed in a period. Every character is compared with itself: its stand at the
/// start of the period, or its first measurement inside the period if it was not measured before. A
/// character first measured later must not count its whole wealth as change. Unknown if any end is unknown.
/// </summary>
public sealed record WealthChange(decimal? Amount, bool FromFirstMeasurement)
{
    public static WealthChange Of(
        IReadOnlyCollection<WealthSnapshot> atStart,
        IReadOnlyCollection<WealthSnapshot> inside,
        IReadOnlyCollection<WealthSnapshot> atEnd)
    {
        ArgumentNullException.ThrowIfNull(atStart);
        ArgumentNullException.ThrowIfNull(inside);
        ArgumentNullException.ThrowIfNull(atEnd);

        var starts = atStart.ToDictionary(snapshot => snapshot.CharacterId, StringComparer.Ordinal);
        var firstInside = inside
            .GroupBy(snapshot => snapshot.CharacterId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.MinBy(snapshot => snapshot.ObservedAt)!, StringComparer.Ordinal);

        decimal? amount = atEnd.Count > 0 ? 0m : null;
        var fromFirst = false;

        foreach (var end in atEnd)
        {
            var hasStart = starts.TryGetValue(end.CharacterId, out var baseline);
            fromFirst |= !hasStart;
            baseline ??= firstInside.GetValueOrDefault(end.CharacterId);

            amount = end.Secured is { } last && baseline?.Secured is { } first ? amount + (last - first) : null;
        }

        return new WealthChange(amount, fromFirst);
    }
}
