using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// All assets of a character, including fitted modules, cargo and container contents. All pages must
/// belong to one ESI snapshot. The first scan becomes the opening stock; later scans store their changes.
/// A scan is dated when ESI built its cache, not when it was read: a unit sold within that hour still shows up and
/// would otherwise look like a new drop once the sale is counted against it (seen 2026-12-10).
/// </summary>
public sealed class AssetSource(AssetStore store, TimeProvider clock) : ISyncSource
{
    /// <summary>How long ESI caches the asset list of a character.</summary>
    public static readonly TimeSpan CacheLifetime = TimeSpan.FromHours(1);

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

        store.SaveScan(context.CharacterId, DataTime(pages, clock.GetUtcNow()), items);

        return SyncSourceResult.Complete;
    }

    // The oldest page decides: its cache was built one lifetime before it expires.
    private static DateTimeOffset DataTime(IReadOnlyList<EsiResponse> pages, DateTimeOffset now)
    {
        var built = pages.Min(page => page.ExpiresAt) - CacheLifetime;

        return built < now ? built : now;
    }
}
