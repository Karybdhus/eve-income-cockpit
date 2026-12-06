using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// Validates the character's industry job and blueprint responses. Anything malformed rejects the whole response.
/// </summary>
public static class EsiIndustryJson
{
    public static IReadOnlyList<IndustryJob> ParseJobs(string body)
    {
        return EsiAssetJson.ParseList<JobDto>(body, "industry jobs").Select(dto => dto.ToJob()).ToList();
    }

    public static IReadOnlyList<OwnedBlueprint> ParseBlueprints(string body)
    {
        return EsiAssetJson.ParseList<BlueprintDto>(body, "blueprints").Select(dto => dto.ToBlueprint()).ToList();
    }

    private sealed record JobDto(
        long JobId,
        long InstallerId,
        int ActivityId,
        string Status,
        long BlueprintId,
        int BlueprintTypeId,
        long BlueprintLocationId,
        long FacilityId,
        long StationId,
        long OutputLocationId,
        int Runs,
        int? LicensedRuns,
        decimal? Probability,
        int? ProductTypeId,
        decimal? Cost,
        int? SuccessfulRuns,
        long? CompletedCharacterId,
        DateTimeOffset StartDate,
        DateTimeOffset EndDate,
        int Duration,
        DateTimeOffset? PauseDate,
        DateTimeOffset? CompletedDate)
    {
        public IndustryJob ToJob()
        {
            if (JobId <= 0 || BlueprintTypeId <= 0 || Runs <= 0 || StartDate == default || EndDate == default || Cost < 0m)
            {
                throw new SyncImportException("Industry job without id, blueprint, runs or dates.");
            }

            var schedule = new JobSchedule(StartDate, EndDate, Duration) { Paused = PauseDate, Completed = CompletedDate };

            return new IndustryJob(JobId, InstallerId, (IndustryActivity)ActivityId, IndustryJobCodes.ParseStatus(Status),
                new JobBlueprint(BlueprintId, BlueprintTypeId, BlueprintLocationId), new JobPlace(FacilityId, StationId, OutputLocationId),
                Runs, ProductTypeId, Cost, schedule)
            {
                LicensedRuns = LicensedRuns,
                Probability = Probability,
                SuccessfulRuns = SuccessfulRuns,
                CompletedCharacterId = CompletedCharacterId,
            };
        }
    }

    private sealed record BlueprintDto(
        long ItemId,
        int TypeId,
        long LocationId,
        string? LocationFlag,
        int Quantity,
        int MaterialEfficiency,
        int TimeEfficiency,
        int Runs)
    {
        public OwnedBlueprint ToBlueprint()
        {
            if (ItemId <= 0 || TypeId <= 0 || Quantity == 0 || Quantity < -2 || MaterialEfficiency is < 0 or > 10 || TimeEfficiency is < 0 or > 20)
            {
                throw new SyncImportException("Blueprint without id, type, quantity or with impossible efficiency.");
            }

            return new OwnedBlueprint(ItemId, TypeId, LocationId, LocationFlag ?? string.Empty, Quantity, MaterialEfficiency, TimeEfficiency, Runs);
        }
    }
}
