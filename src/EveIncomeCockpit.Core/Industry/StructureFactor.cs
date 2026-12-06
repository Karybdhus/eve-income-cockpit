using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// The material factor a job ran with. NPC stations have no bonus. At a player structure the factor comes from the
/// profile valid at the job start; a profile naming the product wins over one for all products. A finished job
/// only sees revisions saved before it finished, so later edits never rewrite it. No or ambiguous profile: unknown.
/// </summary>
public static class StructureFactor
{
    public static decimal? Of(IndustryJob job, IReadOnlyList<StructureProfile> revisions)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(revisions);

        if (job.Place.StationId is >= EveIds.FirstNpcStationId and <= EveIds.LastNpcStationId)
        {
            return 1m;
        }

        var frozenAt = job.Schedule.Completed ?? DateTimeOffset.MaxValue;
        var candidates = revisions
            .Where(revision => revision.SavedAt <= frozenAt && revision.ValidFrom <= job.Schedule.Start)
            .GroupBy(revision => revision.ProfileId)
            .Select(profile => profile.MaxBy(revision => (revision.ValidFrom, revision.Revision))!)
            .Where(profile => Applies(profile, job))
            .ToList();
        var specific = candidates.Where(profile => profile.ProductTypeIds.Count > 0).ToList();
        var chosen = specific.Count > 0 ? specific : candidates;

        return chosen.Count == 1 ? chosen[0].MaterialFactor : null;
    }

    private static bool Applies(StructureProfile profile, IndustryJob job)
    {
        var atFacility = profile.FacilityId == job.Place.FacilityId || profile.FacilityId == job.Place.StationId;
        var forProduct = profile.ProductTypeIds.Count == 0 || (job.ProductTypeId is { } product && profile.ProductTypeIds.Contains(product));

        return profile.Automatic && !profile.Archived && atFacility && forProduct;
    }
}
