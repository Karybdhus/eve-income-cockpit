namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// One saved version of a production profile: a facility with its material factor, optionally only for some
/// products. Editing saves a new revision; archiving saves a revision that ends the profile. A profile without
/// a facility or without a factor is a planning note and never prices a job.
/// </summary>
public sealed record StructureProfile(
    string ProfileId,
    int Revision,
    string Name,
    long? FacilityId,
    decimal? MaterialFactor,
    IReadOnlyList<int> ProductTypeIds,
    DateTimeOffset ValidFrom,
    DateTimeOffset SavedAt)
{
    /// <summary>Only automatic profiles are applied to jobs at their facility; others are for planning only.</summary>
    public bool Automatic { get; init; } = true;

    public bool Archived { get; init; }

    /// <summary>The material rig the user chose; with the structure facts it gives the suggested factor.</summary>
    public RigTier Rig { get; init; } = RigTier.None;

    public StructureDetails Details { get; init; } = StructureDetails.None;

    /// <summary>A material factor is above 0, at most 1 and has at most eight decimals, as EVE shows bonuses.</summary>
    public static bool IsValidFactor(decimal factor)
    {
        return factor > 0m && factor <= 1m && decimal.Round(factor, 8) == factor;
    }
}

/// <summary>Free descriptive fields: they help to recognise the structure and never change any calculation.</summary>
public sealed record StructureDetails(string System, string StructureType, string Rigs, string Note)
{
    public static StructureDetails None { get; } = new(string.Empty, string.Empty, string.Empty, string.Empty);
}
