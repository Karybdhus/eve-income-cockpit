namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// One personal industry job as ESI last reported it. <see cref="Cost"/> is the installation fee; ESI may omit
/// it, and then it is unknown, not 0. <see cref="SuccessfulRuns"/> is set only for delivered jobs.
/// </summary>
public sealed record IndustryJob(
    long JobId,
    long InstallerId,
    IndustryActivity Activity,
    IndustryJobStatus Status,
    JobBlueprint Blueprint,
    JobPlace Place,
    int Runs,
    int? ProductTypeId,
    decimal? Cost,
    JobSchedule Schedule)
{
    public int? LicensedRuns { get; init; }

    public decimal? Probability { get; init; }

    public int? SuccessfulRuns { get; init; }

    public long? CompletedCharacterId { get; init; }
}

/// <summary>The blueprint item a job runs on, by its item id, type and where it sits.</summary>
public sealed record JobBlueprint(long ItemId, int TypeId, long LocationId);

/// <summary>Where a job runs: the facility, its station or structure, and where the output is delivered.</summary>
public sealed record JobPlace(long FacilityId, long StationId, long OutputLocationId);

/// <summary>The job's times; pause and completion are only known once they happened.</summary>
public sealed record JobSchedule(DateTimeOffset Start, DateTimeOffset End, int DurationSeconds)
{
    public DateTimeOffset? Paused { get; init; }

    public DateTimeOffset? Completed { get; init; }
}
