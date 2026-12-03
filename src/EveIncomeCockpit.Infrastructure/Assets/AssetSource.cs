using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// All assets of a character, including fitted modules, cargo and container contents. All pages must
/// belong to one ESI snapshot. The first scan becomes the opening stock; later scans store their changes.
/// </summary>
public sealed class AssetSource(AssetStore store, TimeProvider clock) : ISyncSource
{
    public string Id => "assets";

    public DataModule OwningModule => DataModule.Assets;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Assets];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = new EsiRequest($"/characters/{context.CharacterId}/assets", AssetRoutes.CharacterAssets, context.CharacterId);
        var pages = await context.Pages.ReadAllAsync(request, cancellationToken).ConfigureAwait(false);
        var items = pages.SelectMany(page => EsiAssetJson.ParseAssets(page.Body)).ToList();

        if (items.GroupBy(item => item.ItemId).Any(group => group.Count() > 1))
        {
            throw new SyncImportException("The same asset appears twice in one scan; retry after the cache expires.");
        }

        store.SaveScan(context.CharacterId, clock.GetUtcNow(), items);

        return SyncSourceResult.Complete;
    }
}
