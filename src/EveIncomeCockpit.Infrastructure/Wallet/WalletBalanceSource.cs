using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// The current wallet balance. Only a new ESI answer is stored; a cached or revalidated one adds nothing.
/// </summary>
public sealed class WalletBalanceSource(WalletStore store) : ISyncSource
{
    public string Id => "wallet-balance";

    public DataModule OwningModule => DataModule.Income;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Wallet];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = new EsiRequest($"/characters/{context.CharacterId}/wallet", WalletRoutes.RateGroup, context.CharacterId);
        var response = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);

        if (response.Outcome == EsiOutcome.Updated)
        {
            store.SaveBalance(context.CharacterId, response.FetchedAt, EsiWalletJson.ParseBalance(response.Body));
        }

        return SyncSourceResult.Complete;
    }
}
