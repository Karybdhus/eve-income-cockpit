using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// The wallet journal (ESI keeps about 30 days). Pages may carry their own cache times, so they are merged
/// by entry id: the same id on two pages must be identical, otherwise the whole batch is rejected.
/// </summary>
public sealed class WalletJournalSource(WalletStore store) : ISyncSource
{
    public string Id => "wallet-journal";

    public DataModule OwningModule => DataModule.Income;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Wallet];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = new EsiRequest($"/characters/{context.CharacterId}/wallet/journal", WalletRoutes.RateGroup, context.CharacterId);
        var pages = await context.Pages.ReadAllAsync(request, cancellationToken, PageVersioning.IndependentPages).ConfigureAwait(false);

        if (pages.All(page => page.Outcome != EsiOutcome.Updated))
        {
            return SyncSourceResult.Complete;
        }

        var owner = long.Parse(context.CharacterId, CultureInfo.InvariantCulture);
        store.SaveJournal(MergeById(pages.SelectMany(page => EsiWalletJson.ParseJournal(page.Body, owner))));

        return SyncSourceResult.Complete;
    }

    private static List<JournalEntry> MergeById(IEnumerable<JournalEntry> entries)
    {
        var byId = new Dictionary<long, JournalEntry>();

        foreach (var entry in entries)
        {
            if (byId.TryGetValue(entry.Id, out var seen) && seen != entry)
            {
                throw new SyncImportException("Conflicting journal entry across pages; retry after the cache expires.");
            }

            byId[entry.Id] = entry;
        }

        return [.. byId.Values];
    }
}
