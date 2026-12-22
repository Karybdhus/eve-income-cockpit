namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// What each character's wealth in a period is compared with: its stand at the start of the period, or its first
/// measurement inside it. A character first measured later must not count its whole wealth as change.
/// </summary>
internal static class WealthBaseline
{
    public static IReadOnlyDictionary<string, WealthSnapshot> Of(IEnumerable<WealthSnapshot> atStart, IEnumerable<WealthSnapshot> inside)
    {
        var baselines = inside
            .GroupBy(snapshot => snapshot.CharacterId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.MinBy(snapshot => snapshot.ObservedAt)!, StringComparer.Ordinal);

        foreach (var snapshot in atStart)
        {
            baselines[snapshot.CharacterId] = snapshot;
        }

        return baselines;
    }
}
