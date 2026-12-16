using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.App.ViewModels.Industry;

/// <summary>One job in the job list. A cost that is not known says what is missing.</summary>
public sealed class IndustryJobRowViewModel(IndustryJobRow row)
{
    public string Start { get; } = UiText.DateTime(row.Job.Schedule.Start);

    public DateTimeOffset StartSort { get; } = row.Job.Schedule.Start;

    public string End { get; } = UiText.DateTime(row.Job.Schedule.Completed ?? row.Job.Schedule.End);

    public DateTimeOffset EndSort { get; } = row.Job.Schedule.Completed ?? row.Job.Schedule.End;

    public string Character { get; } = row.Character;

    public string Activity { get; } = UiText.ActivityName(row.Job.Activity);

    public string Product { get; } = row.Product;

    public string Runs { get; } = UiText.Quantity(row.Job.Runs);

    public int RunsSort { get; } = row.Job.Runs;

    public string Status { get; } = UiText.JobStatusName(row.Job.Status);

    public string Facility { get; } = row.DefaultStructure ? UiText.WithDefaultStructure(row.Facility) : row.Facility;

    public string Fee { get; } = row.Fees is { } fees ? UiText.TableIsk(fees) : UiText.NotFetched;

    public decimal FeeSort { get; } = row.Fees ?? decimal.MinValue;

    public string UnitCost { get; } = CostText(row);

    public decimal UnitCostSort { get; } = row.UnitCost ?? decimal.MinValue;

    // With all facts known, a missing cost means the job is not delivered yet or a material had no price.
    private static string CostText(IndustryJobRow row)
    {
        return (row.UnitCost, row.CostState) switch
        {
            ({ } cost, _) => UiText.TableIsk(cost),
            (null, JobCostState.Known) => row.Job.Status == IndustryJobStatus.Delivered ? UiText.NotFetched : UiText.NotDeliveredYet,
            _ => UiText.JobCostStateName(row.CostState),
        };
    }
}
