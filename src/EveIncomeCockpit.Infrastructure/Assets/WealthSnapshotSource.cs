using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Values the character's wealth after the asset, order and price steps. Each part counts only if it was
/// confirmed recently; a part whose last read failed is stored as unknown, never as an old or zero value.
/// </summary>
public sealed class WealthSnapshotSource(AssetModuleStores sources, TimeProvider clock) : ISyncSource
{
    public string Id => "wealth-snapshot";

    public DataModule OwningModule => DataModule.Assets;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Wallet];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var now = clock.GetUtcNow();
        var wallet = await ReadWalletAsync(context, cancellationToken).ConfigureAwait(false);
        var orders = FreshOrders(context.CharacterId, now);
        var snapshot = new WealthSnapshot(context.CharacterId, now, wallet, ValueAssets(context.CharacterId, now),
            orders?.BuyEscrow, orders?.SellPending);

        sources.Wealth.Save(snapshot);

        return snapshot.MissingParts.Count == 0
            ? SyncSourceResult.Complete
            : SyncSourceResult.PartialCoverage("Wealth snapshot without " + string.Join(", ", snapshot.MissingParts) + ".");
    }

    // Same request and cache entry as the income module's balance source: no extra ESI call when it is fresh.
    private async Task<decimal?> ReadWalletAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        try
        {
            var request = new EsiRequest($"/characters/{context.CharacterId}/wallet", WalletRoutes.RateGroup, context.CharacterId);
            var response = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);
            var balance = EsiWalletJson.ParseBalance(response.Body);

            if (response.Outcome == EsiOutcome.Updated)
            {
                sources.Wallet.SaveBalance(context.CharacterId, response.FetchedAt, balance);
            }

            return balance;
        }
        catch (EsiException error) when (error.Kind != EsiErrorKind.RateLimited)
        {
            return null;
        }
    }

    private AssetValue? ValueAssets(string characterId, DateTimeOffset now)
    {
        if (sources.Assets.LatestScan(characterId) is not { } scan || scan.ConfirmedAt < now - AssetRoutes.Freshness)
        {
            return null;
        }

        var types = sources.Types.All();

        return AssetValuation.Value(sources.Assets.CurrentItems(characterId), sources.Prices.Book(), types.GetValueOrDefault);
    }

    private OrderTotals? FreshOrders(string characterId, DateTimeOffset now)
    {
        return sources.Orders.Current(characterId) is { } current && current.ConfirmedAt >= now - AssetRoutes.Freshness
            ? OrderTotals.Of(current.Orders)
            : null;
    }
}
