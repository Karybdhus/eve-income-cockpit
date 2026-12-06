using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// The character's industry jobs, completed ones included, merged by job id into the local archive.
/// </summary>
public sealed class IndustryJobSource(IndustryJobStore store, TimeProvider clock) : ISyncSource
{
    public string Id => "industry-jobs";

    public DataModule OwningModule => DataModule.Industry;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.IndustryJobs];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = new EsiRequest($"/characters/{context.CharacterId}/industry/jobs", IndustryRoutes.CharacterIndustry, context.CharacterId)
        {
            Query = new Dictionary<string, string> { ["include_completed"] = "true" },
        };
        var response = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);
        store.SaveObserved(context.CharacterId, clock.GetUtcNow(), EsiIndustryJson.ParseJobs(response.Body));

        return SyncSourceResult.Complete;
    }
}
