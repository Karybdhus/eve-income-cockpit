using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// The character's open market orders. A successful read replaces the stored set; an empty list is a
/// real "no open orders", which is different from never having read them.
/// </summary>
public sealed class MarketOrderSource(MarketOrderStore store, TimeProvider clock) : ISyncSource
{
    public string Id => "market-orders";

    public DataModule OwningModule => DataModule.Assets;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.MarketOrders];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = new EsiRequest($"/characters/{context.CharacterId}/orders", AssetRoutes.CharacterMarket, context.CharacterId);
        var response = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);

        store.Replace(context.CharacterId, clock.GetUtcNow(), EsiAssetJson.ParseOrders(response.Body));

        return SyncSourceResult.Complete;
    }
}
