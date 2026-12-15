using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Loyalty;

/// <summary>
/// The character's loyalty point balances. Only a new ESI answer becomes a snapshot; a cached or revalidated one
/// means the balances did not change.
/// </summary>
public sealed class LoyaltyPointsSource(LoyaltyStore store) : ISyncSource
{
    public const string SourceId = "loyalty-points";

    // A local rate limit group of its own; ESI groups the route with the other character routes server-side.
    private const string RateGroup = "char-loyalty";

    public string Id => SourceId;

    public DataModule OwningModule => DataModule.Incursions;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Loyalty];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = new EsiRequest($"/characters/{context.CharacterId}/loyalty/points", RateGroup, context.CharacterId);
        var response = await context.Esi.GetAsync(request, cancellationToken).ConfigureAwait(false);

        if (response.Outcome == EsiOutcome.Updated)
        {
            store.Save(context.CharacterId, response.FetchedAt, Parse(response.Body));
        }

        return SyncSourceResult.Complete;
    }

    internal static Dictionary<long, long> Parse(string body)
    {
        var balances = new Dictionary<long, long>();

        foreach (var dto in EsiAssetJson.ParseList<PointsDto>(body, "loyalty points"))
        {
            if (dto.LoyaltyPoints < 0 || !balances.TryAdd(dto.CorporationId, dto.LoyaltyPoints))
            {
                throw new SyncImportException("ESI loyalty points have a negative or repeated balance.");
            }
        }

        return balances;
    }

    private sealed record PointsDto(long CorporationId, long LoyaltyPoints);
}
