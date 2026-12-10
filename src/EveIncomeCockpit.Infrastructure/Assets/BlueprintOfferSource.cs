using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Prices researched blueprint originals from public contracts (user, 2026-12-10). ESI cannot serve this: its
/// contract list has no items, and reading the items of every contract would take tens of thousands of requests.
/// EVE Ref's snapshot (about 6 MB, refreshed every 30 minutes) mirrors those endpoints; it is read at most once a
/// day and only while a character owns a blueprint original. Its data is used locally, never passed on.
/// </summary>
public sealed class BlueprintOfferSource(HttpClient http, BlueprintOfferStore store, TimeProvider clock) : ISyncSource
{
    private static readonly Uri SnapshotUrl = new("https://data.everef.net/public-contracts/public-contracts-latest.v2.tar.bz2");
    private static readonly TimeSpan ReadInterval = TimeSpan.FromDays(1);

    public string Id => "blueprint-contract-offers";

    public DataModule OwningModule => DataModule.Industry;

    public IReadOnlyList<string> RequiredScopes { get; } = [];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();

        if (store.LastRead() is { } lastRead && now - lastRead < ReadInterval)
        {
            return SyncSourceResult.Complete;
        }

        var owned = store.OwnedOriginalTypes();

        if (owned.Count == 0)
        {
            return SyncSourceResult.Complete;
        }

        try
        {
            var offers = await ReadOffersAsync(owned, now, cancellationToken).ConfigureAwait(false);
            store.Replace(now, offers);

            return SyncSourceResult.Complete;
        }
        catch (Exception error) when (error is HttpRequestException or InvalidDataException or FormatException or KeyNotFoundException or SyncImportException
            || (error is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return SyncSourceResult.PartialCoverage("Blueprint contract offers kept from an earlier read.");
        }
    }

    private async Task<IReadOnlyDictionary<BlueprintResearch, decimal>> ReadOffersAsync(IReadOnlySet<int> owned, DateTimeOffset now, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(SnapshotUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        // Decompressing runs synchronously, so the archive is downloaded first instead of read from the network.
        using var archive = new MemoryStream();
        await response.Content.CopyToAsync(archive, cancellationToken).ConfigureAwait(false);
        archive.Position = 0;

        var (contracts, items) = PublicContractSnapshot.Read(archive, owned);

        return BlueprintOffers.Lowest(contracts, items, now);
    }
}
