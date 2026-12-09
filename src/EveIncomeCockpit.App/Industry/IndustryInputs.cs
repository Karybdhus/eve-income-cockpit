using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Core.Provenance;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Industry;

/// <summary>
/// Gathers what each stored job needs for costing (recipe, ME at the start, structure factor, paid fees) and turns
/// manufacturing and reaction jobs into material consumption and industry lots for FIFO.
/// </summary>
public sealed class IndustryInputs(IndustryStores stores, Func<RecipeBook> recipes, WalletStore wallet, LocationNameStore locations)
{
    public IndustrySteps Build(LotPools pools, IReadOnlyCollection<Acquisition> purchases)
    {
        ArgumentNullException.ThrowIfNull(pools);
        ArgumentNullException.ThrowIfNull(purchases);

        var jobs = stores.Jobs.All().Select(stored => stored.Job).ToList();
        var facts = FactsOf(jobs, pools, purchases);
        var consumption = new List<Disposal>();
        var outputs = new List<Acquisition>();

        foreach (var job in jobs.Where(IndustryJobLots.IsProduction))
        {
            var used = IndustryJobLots.Consumption(job, facts[job.JobId]);
            consumption.AddRange(used);

            if (IndustryJobLots.Output(job, facts[job.JobId], used) is { } lot)
            {
                outputs.Add(lot);
            }
        }

        return new IndustrySteps(jobs, facts, consumption, outputs);
    }

    /// <summary>What was paid per job, positive: every journal entry that names the job.</summary>
    public IReadOnlyDictionary<long, decimal> PaidFees()
    {
        return wallet.Journal(DateTimeOffset.MinValue, DateTimeOffset.MaxValue)
            .Where(entry => entry.ContextIdType == IndustryRunningCosts.JobContext && entry.ContextId is not null && entry.Amount is not null)
            .GroupBy(entry => entry.ContextId!.Value)
            .ToDictionary(group => group.Key, group => -group.Sum(entry => entry.Amount!.Value));
    }

    private Dictionary<long, JobFacts> FactsOf(List<IndustryJob> jobs, LotPools pools, IReadOnlyCollection<Acquisition> purchases)
    {
        var sightings = stores.Blueprints.Sightings();
        var profiles = stores.Structures.Revisions();
        var structures = locations.StructureFacts();
        var fees = PaidFees();
        var researchEnds = jobs
            .Where(job => job.Activity == IndustryActivity.MaterialEfficiencyResearch && job.Status == IndustryJobStatus.Delivered)
            .ToLookup(job => job.Blueprint.ItemId, job => job.Schedule.Completed ?? job.Schedule.End);
        var boughtBlueprints = purchases.Where(lot => lot.Origin == LotOrigin.ContractPurchase).ToLookup(lot => lot.TypeId, lot => lot.At);

        return jobs.ToDictionary(job => job.JobId, job =>
        {
            var seen = sightings.GetValueOrDefault(job.Blueprint.ItemId, []);
            var factor = StructureFactor.Of(job, profiles, structures.GetValueOrDefault(job.Place.StationId)?.TypeId);

            return new JobFacts(
                recipes().Find(job.Blueprint.TypeId, job.Activity),
                BlueprintEfficiency.MaterialAt(seen, job.Schedule.Start, researchEnds[job.Blueprint.ItemId]),
                factor.Factor,
                fees.TryGetValue(job.JobId, out var paid) ? paid : job.Cost,
                pools.Of(job.InstallerId))
            {
                DefaultStructure = factor.IsDefault,
                BlueprintCostOpen = seen.Any(sighting => sighting.IsCopy) && boughtBlueprints[job.Blueprint.TypeId].Any(at => at <= job.Schedule.Start),
            };
        });
    }
}

/// <summary>The jobs with their facts, and the FIFO steps they produce.</summary>
public sealed record IndustrySteps(
    IReadOnlyList<IndustryJob> Jobs, IReadOnlyDictionary<long, JobFacts> Facts, IReadOnlyList<Disposal> Consumption, IReadOnlyList<Acquisition> Outputs)
{
    public static IndustrySteps None { get; } = new([], new Dictionary<long, JobFacts>(), [], []);
}
