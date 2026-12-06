using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.Tests.Industry;

internal static class IndustrySamples
{
    public const long Sotiyo = 1_035_000_000_001;
    public const long NpcStation = 60003760;

    public static IndustryJob Job(
        long id, DateTimeOffset start, long station = Sotiyo, int product = 2001, IndustryJobStatus status = IndustryJobStatus.Delivered, int runs = 10)
    {
        var schedule = new JobSchedule(start, start.AddDays(1), 86_400)
        {
            Completed = status == IndustryJobStatus.Delivered ? start.AddDays(1) : null,
        };

        return new IndustryJob(id, 1, IndustryActivity.Manufacturing, status, new JobBlueprint(500 + id, 1001, station),
            new JobPlace(station, station, station), runs, product, null, schedule)
        {
            SuccessfulRuns = status == IndustryJobStatus.Delivered ? runs : null,
        };
    }

    public static StructureProfile Profile(string id, decimal? factor, DateTimeOffset from, DateTimeOffset saved, params int[] products)
    {
        return new StructureProfile(id, 1, "Sotiyo " + id, Sotiyo, factor, products, from, saved);
    }
}
