using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Prices item types from the public ESI order book of The Forge, restricted to Jita 4-4 (by default the
/// character's assets; other modules pass the types they value, such as mined ore),
/// plus CCP's average prices as a labelled fallback. Public requests carry no token and no inventory data
/// beyond the type id; ESI's cache (about five minutes) is honoured, so a second character reuses it.
/// </summary>
public sealed class JitaPriceSource(PriceStore prices, string id, DataModule owningModule, Func<string, IEnumerable<int>> neededTypes, TimeProvider clock)
    : ISyncSource
{
    public JitaPriceSource(PriceStore prices, AssetStore assets, TimeProvider clock)
        : this(prices, "jita-prices", DataModule.Assets, characterId => AssetTypes(assets, characterId), clock)
    {
    }

    /// <summary>Single slow order books tolerated per run before the step fails and waits for a retry.</summary>
    public const int MaxTimeouts = 3;

    public string Id => id;

    public DataModule OwningModule => owningModule;

    public IReadOnlyList<string> RequiredScopes { get; } = [];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var typeIds = neededTypes(context.CharacterId).Distinct().Order().ToList();

        var skipped = 0;
        var timeouts = 0;

        foreach (var typeId in typeIds)
        {
            try
            {
                prices.SaveQuote(await ReadQuoteAsync(context.Pages, typeId, cancellationToken).ConfigureAwait(false));
            }
            catch (EsiException error) when (error.Kind == EsiErrorKind.InconsistentPages)
            {
                // The order book changed between pages; the last good quote stays until the next sync.
                skipped++;
            }
            catch (EsiException error) when (error.Kind == EsiErrorKind.Timeout && timeouts < MaxTimeouts)
            {
                // One slow order book must not drop every other price; repeated timeouts mean ESI itself struggles.
                timeouts++;
                skipped++;
            }
        }

        await ReadAveragesAsync(context.Esi, cancellationToken).ConfigureAwait(false);

        return skipped == 0
            ? SyncSourceResult.Complete
            : SyncSourceResult.PartialCoverage($"{skipped} Jita prices kept from an earlier read.");
    }

    private static IEnumerable<int> AssetTypes(AssetStore assets, string characterId)
    {
        return assets.CurrentItems(characterId).Where(item => !item.IsBlueprintCopy).Select(item => item.TypeId);
    }

    private async Task<JitaQuote> ReadQuoteAsync(EsiPageReader pages, int typeId, CancellationToken cancellationToken)
    {
        var path = "/markets/" + EveIds.RegionTheForge.ToString(CultureInfo.InvariantCulture) + "/orders";
        var request = new EsiRequest(path, AssetRoutes.PublicMarket)
        {
            Query = new Dictionary<string, string>
            {
                ["order_type"] = "all",
                ["type_id"] = typeId.ToString(CultureInfo.InvariantCulture),
            },
        };
        var responses = await pages.ReadAllAsync(request, cancellationToken).ConfigureAwait(false);
        var orders = responses.SelectMany(response => EsiMarketJson.ParseRegionOrders(response.Body));

        return JitaQuote.FromOrders(typeId, orders, EveIds.StationJita44, clock.GetUtcNow());
    }

    private async Task ReadAveragesAsync(EsiClient esi, CancellationToken cancellationToken)
    {
        var response = await esi.GetAsync(new EsiRequest("/markets/prices", AssetRoutes.PublicMarket), cancellationToken).ConfigureAwait(false);

        if (response.Outcome == EsiOutcome.Updated)
        {
            prices.SaveAverages(EsiMarketJson.ParseAveragePrices(response.Body), clock.GetUtcNow());
        }
    }
}
