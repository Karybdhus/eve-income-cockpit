namespace EveIncomeCockpit.Core.Sessions;

/// <summary>
/// Splits timed events into sessions: an event less than the gap after the previous one continues its session, a
/// longer pause starts a new one. For activities that leave only payments behind, not a start and an end.
/// </summary>
public static class GapSessions
{
    public static IReadOnlyList<IReadOnlyList<T>> Split<T>(IEnumerable<T> events, Func<T, DateTimeOffset> timeOf, TimeSpan gap)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(timeOf);

        var sessions = new List<IReadOnlyList<T>>();
        List<T>? current = null;
        DateTimeOffset? last = null;

        foreach (var item in events.OrderBy(timeOf))
        {
            var at = timeOf(item);

            if (current is null || at - last >= gap)
            {
                current = [];
                sessions.Add(current);
            }

            current.Add(item);
            last = at;
        }

        return sessions;
    }
}
