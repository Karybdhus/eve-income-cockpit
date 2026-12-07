namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// The material efficiency a job ran with. A copy never changes its ME, so any sighting tells it. An original can
/// be researched: the last sighting up to the job start counts; a later sighting only if no ME research on that
/// item ended between the job start and that sighting; otherwise it is unknown. A blueprint never seen in a library
/// scan counts as ME 0: such copies came as drops, and dropped copies have no ME research (user decision 2026-12-07).
/// </summary>
public static class BlueprintEfficiency
{
    public static int? MaterialAt(IReadOnlyList<EfficiencySighting> sightings, DateTimeOffset jobStart, IEnumerable<DateTimeOffset> researchEnds)
    {
        ArgumentNullException.ThrowIfNull(sightings);
        ArgumentNullException.ThrowIfNull(researchEnds);

        if (sightings.Count == 0)
        {
            return 0;
        }

        if (sightings.Any(sighting => sighting.IsCopy))
        {
            return sightings.MinBy(sighting => sighting.FirstSeen)!.MaterialEfficiency;
        }

        if (sightings.Where(sighting => sighting.FirstSeen <= jobStart).MaxBy(sighting => sighting.FirstSeen) is { } before)
        {
            return before.MaterialEfficiency;
        }

        var after = sightings.MinBy(sighting => sighting.FirstSeen)!;
        var researched = researchEnds.Any(end => end > jobStart && end <= after.FirstSeen);

        return researched ? null : after.MaterialEfficiency;
    }
}
