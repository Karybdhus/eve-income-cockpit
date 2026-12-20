using System.Collections.Concurrent;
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
/// beyond the type id. A quote stays current for a day, so a type is read at most once a day across all
/// characters and modules; types valued by the CCP average (blueprints, capitals) are never read here.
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

    /// <summary>
    /// Order books read at the same time. One page each, so eight cost about 16 of the 12000 tokens the market
    /// group grants per 15 minutes; the rate guard still pauses before the bucket runs low.
    /// </summary>
    public const int ParallelReads = 8;

    /// <summary>
    /// How long a Jita quote is used before it is read again (user, 2026-12-20): prices only value assets, ore,
    /// colonies and buyback offers; trading profit comes from the journal and never from these quotes.
    /// </summary>
    public static readonly TimeSpan QuoteStaysCurrent = TimeSpan.FromHours(24);

    public string Id => id;

    public DataModule OwningModule => owningModule;

    public IReadOnlyList<string> RequiredScopes { get; } = [];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var typeIds = TypesToRead(context.CharacterId);
        var skipped = await ReadQuotesAsync(context.Pages, typeIds, cancellationToken).ConfigureAwait(false);

        await ReadAveragesAsync(context.Esi, cancellationToken).ConfigureAwait(false);

        return skipped == 0
            ? SyncSourceResult.Complete
            : SyncSourceResult.PartialCoverage($"{skipped} Jita prices kept from an earlier read.");
    }

    private static IEnumerable<int> AssetTypes(AssetStore assets, string characterId)
    {
        return assets.CurrentItems(characterId).Where(item => !item.IsBlueprintCopy).Select(item => item.TypeId);
    }

    // A quote younger than a day and a type the CCP average prices anyway cost no request.
    private List<int> TypesToRead(string characterId)
    {
        var currentSince = clock.GetUtcNow() - QuoteStaysCurrent;
        var current = prices.Quotes().Where(quote => quote.ObservedAt >= currentSince).Select(quote => quote.TypeId).ToHashSet();
        var averageOnly = prices.NoJitaPriceTypeIds();

        return neededTypes(characterId)
            .Distinct()
            .Where(typeId => !current.Contains(typeId) && !averageOnly.Contains(typeId))
            .Order()
            .ToList();
    }

    // Quotes read before a failure are still stored, so a retry only reads what is missing.
    private async Task<int> ReadQuotesAsync(EsiPageReader pages, List<int> typeIds, CancellationToken cancellationToken)
    {
        var quotes = new ConcurrentBag<JitaQuote>();
        var skipped = 0;
        var timeouts = 0;
        var options = new ParallelOptions { MaxDegreeOfParallelism = ParallelReads, CancellationToken = cancellationToken };

        try
        {
            await Parallel.ForEachAsync(typeIds, options, async (typeId, token) =>
            {
                try
                {
                    quotes.Add(await ReadQuoteAsync(pages, typeId, token).ConfigureAwait(false));
                }
                catch (EsiException error) when (error.Kind == EsiErrorKind.InconsistentPages)
                {
                    // The order book changed between pages; the last good quote stays until the next sync.
                    Interlocked.Increment(ref skipped);
                }
                catch (EsiException error) when (error.Kind == EsiErrorKind.Timeout && Interlocked.Increment(ref timeouts) <= MaxTimeouts)
                {
                    // One slow order book must not drop every other price; repeated timeouts mean ESI itself struggles.
                    Interlocked.Increment(ref skipped);
                }
            }).ConfigureAwait(false);
        }
        finally
        {
            prices.SaveQuotes(quotes);
        }

        return skipped;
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
