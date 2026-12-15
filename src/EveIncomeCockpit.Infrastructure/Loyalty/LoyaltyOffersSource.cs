using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Corporation;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Loyalty;

/// <summary>
/// The public offers of every loyalty point store the character holds or held points with, and the names of those
/// corporations. ESI caches the offers for a day, so repeated syncs cost no request. A corporation without a store
/// answers 404; that is remembered as an empty set for a week instead of asking again at every sync, because every
/// 404 counts against ESI's error limit.
/// </summary>
public sealed class LoyaltyOffersSource(LoyaltyStore balances, LoyaltyOfferStore offers, PublicNameStore names, TimeProvider clock) : ISyncSource
{
    public const string SourceId = "loyalty-offers";

    private const string RateGroup = "loyalty-store";

    private const int NameLookupsPerRun = 20;

    private static readonly TimeSpan NoStoreKeptFor = TimeSpan.FromDays(7);

    public string Id => SourceId;

    public DataModule OwningModule => DataModule.Incursions;

    public IReadOnlyList<string> RequiredScopes { get; } = [];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var characterId = long.Parse(context.CharacterId, CultureInfo.InvariantCulture);
        var corporations = balances.All()
            .Where(snapshot => snapshot.CharacterId == characterId)
            .SelectMany(snapshot => snapshot.PointsByCorporation.Keys)
            .Distinct()
            .Order()
            .ToList();

        var catalog = offers.Catalog();

        foreach (var corporationId in corporations.Where(corporationId => NeedsRead(catalog, corporationId)))
        {
            await ReadOffersAsync(context.Esi, corporationId, cancellationToken).ConfigureAwait(false);
        }

        await ReadNamesAsync(context.Esi, corporations, cancellationToken).ConfigureAwait(false);

        return SyncSourceResult.Complete;
    }

    internal static List<LoyaltyOffer> Parse(long corporationId, string body)
    {
        return EsiAssetJson.ParseList<OfferDto>(body, "loyalty store offers")
            .Select(dto => dto.Quantity <= 0 || dto.LpCost < 0 || dto.IskCost < 0
                ? throw new SyncImportException("ESI loyalty store offer with a negative cost or no quantity.")
                : new LoyaltyOffer(corporationId, dto.OfferId, dto.TypeId, dto.Quantity, dto.LpCost, dto.IskCost,
                    (dto.RequiredItems ?? []).Select(item => new OfferItem(item.TypeId, item.Quantity)).ToList()))
            .ToList();
    }

    private bool NeedsRead(OfferCatalog catalog, long corporationId)
    {
        return catalog.Newest(corporationId) is not { Offers.Count: 0 } noStore || clock.GetUtcNow() - noStore.FetchedAt > NoStoreKeptFor;
    }

    private async Task ReadOffersAsync(EsiClient esi, long corporationId, CancellationToken cancellationToken)
    {
        var path = "/loyalty/stores/" + Text(corporationId) + "/offers";

        try
        {
            var response = await esi.GetAsync(new EsiRequest(path, RateGroup), cancellationToken).ConfigureAwait(false);

            if (response.Outcome == EsiOutcome.Updated)
            {
                offers.SaveIfChanged(corporationId, response.FetchedAt, Parse(corporationId, response.Body));
            }
        }
        catch (EsiException error) when (error.StatusCode == 404)
        {
            offers.SaveIfChanged(corporationId, clock.GetUtcNow(), []);
        }
    }

    private async Task ReadNamesAsync(EsiClient esi, List<long> corporations, CancellationToken cancellationToken)
    {
        var known = names.All();

        foreach (var corporationId in corporations.Where(id => !known.ContainsKey(id)).Take(NameLookupsPerRun))
        {
            var response = await esi.GetAsync(new EsiRequest("/corporations/" + Text(corporationId), CorporationRoutes.Corporation), cancellationToken).ConfigureAwait(false);
            names.Save(corporationId, EsiMarketJson.ParseName(response.Body));
        }
    }

    private static string Text(long id)
    {
        return id.ToString(CultureInfo.InvariantCulture);
    }

    private sealed record OfferDto(long OfferId, int TypeId, long Quantity, long LpCost, long IskCost, List<RequiredItemDto>? RequiredItems);

    private sealed record RequiredItemDto(int TypeId, long Quantity);
}
