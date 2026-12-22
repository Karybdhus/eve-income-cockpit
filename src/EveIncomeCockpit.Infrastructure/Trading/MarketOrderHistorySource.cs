using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Trading;

/// <summary>
/// The character's closed market orders of the last 90 days, added to the order archive so broker fees of
/// filled, cancelled and expired orders can be bound to them, with the units each had left in the end.
/// </summary>
public sealed class MarketOrderHistorySource(MarketOrderArchive archive, OrderReadingStore readings, TimeProvider clock) : ISyncSource
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromHours(1);

    public string Id => "market-order-history";

    public DataModule OwningModule => DataModule.Assets;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.MarketOrders];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = new EsiRequest($"/characters/{context.CharacterId}/orders/history", AssetRoutes.CharacterMarket, context.CharacterId);
        var pages = await context.Pages.ReadAllAsync(request, cancellationToken, PageVersioning.IndependentPages).ConfigureAwait(false);
        var orders = pages.SelectMany(page => EsiAssetJson.ParseOrders(page.Body)).ToList();

        archive.Save(context.CharacterId, orders);
        readings.Save(context.CharacterId, OrderDataTime.Of(pages, CacheLifetime, clock.GetUtcNow()), orders);

        return SyncSourceResult.Complete;
    }
}
