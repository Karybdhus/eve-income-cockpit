using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// The material factor a job ran with. NPC stations have no bonus. At a player structure the factor comes from the
/// profile valid at the job start; a profile naming the product wins over one for all products. A finished job
/// only sees revisions saved before it finished, so later edits never rewrite it. Without a profile the structure
/// counts as one without rigs (user, 2026-12-09): the highest material cost it can have, until the user assigns
/// a profile. Two profiles that both apply leave the factor unknown.
/// </summary>
public static class StructureFactor
{
    public static MaterialFactorChoice Of(IndustryJob job, IReadOnlyList<StructureProfile> revisions, int? structureTypeId)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(revisions);

        if (job.Place.StationId is >= EveIds.FirstNpcStationId and <= EveIds.LastNpcStationId)
        {
            return new MaterialFactorChoice(1m, false);
        }

        var chosen = ProfilesFor(job, revisions);

        return chosen.Count switch
        {
            0 => new MaterialFactorChoice(Default(structureTypeId), true),
            1 => new MaterialFactorChoice(chosen[0].MaterialFactor, false),
            _ => new MaterialFactorChoice(null, false),
        };
    }

    /// <summary>A structure without rigs keeps only its role bonus; an unknown structure type gets none.</summary>
    public static decimal Default(int? structureTypeId)
    {
        return structureTypeId is { } typeId ? 1m - StructureBonus.RoleBonus(typeId) : 1m;
    }

    private static List<StructureProfile> ProfilesFor(IndustryJob job, IReadOnlyList<StructureProfile> revisions)
    {

        var frozenAt = job.Schedule.Completed ?? DateTimeOffset.MaxValue;
        var candidates = revisions
            .Where(revision => revision.SavedAt <= frozenAt && revision.ValidFrom <= job.Schedule.Start)
            .GroupBy(revision => revision.ProfileId)
            .Select(profile => profile.MaxBy(revision => (revision.ValidFrom, revision.Revision))!)
            .Where(profile => Applies(profile, job))
            .ToList();
        var specific = candidates.Where(profile => profile.ProductTypeIds.Count > 0).ToList();

        return specific.Count > 0 ? specific : candidates;
    }

    private static bool Applies(StructureProfile profile, IndustryJob job)
    {
        var atFacility = profile.FacilityId == job.Place.FacilityId || profile.FacilityId == job.Place.StationId;
        var forProduct = profile.ProductTypeIds.Count == 0 || (job.ProductTypeId is { } product && profile.ProductTypeIds.Contains(product));

        return profile.Automatic && !profile.Archived && atFacility && forProduct;
    }
}

/// <summary>The factor to use and whether it is the default for a structure without a profile.</summary>
public sealed record MaterialFactorChoice(decimal? Factor, bool IsDefault);
