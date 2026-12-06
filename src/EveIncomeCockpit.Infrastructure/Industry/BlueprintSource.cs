using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// The character's blueprint library with material and time efficiency and remaining runs. All pages must belong
/// to one version, otherwise a blueprint moved between pages would be counted twice or lost.
/// </summary>
public sealed class BlueprintSource(BlueprintStore store, TimeProvider clock) : ISyncSource
{
    public string Id => "blueprints";

    public DataModule OwningModule => DataModule.Industry;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Blueprints];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = new EsiRequest($"/characters/{context.CharacterId}/blueprints", IndustryRoutes.CharacterIndustry, context.CharacterId);
        var pages = await context.Pages.ReadAllAsync(request, cancellationToken).ConfigureAwait(false);
        store.Replace(context.CharacterId, clock.GetUtcNow(), pages.SelectMany(page => EsiIndustryJson.ParseBlueprints(page.Body)).ToList());

        return SyncSourceResult.Complete;
    }
}
