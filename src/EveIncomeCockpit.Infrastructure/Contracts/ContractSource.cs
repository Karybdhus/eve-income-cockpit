using System.Globalization;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Infrastructure.Esi;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Contracts;

/// <summary>
/// The character's personal contracts and their items. The list is merged by contract id into the local
/// archive. Items are read once per item contract, open ones first, a limited number per run; a 404 marks
/// them unavailable (never an empty list), and a rate limit stops the reading and keeps what was read.
/// </summary>
public sealed class ContractSource(ContractStore store, TimeProvider clock) : ISyncSource
{
    public string Id => "contracts";

    public DataModule OwningModule => DataModule.Contracts;

    public IReadOnlyList<string> RequiredScopes { get; } = [EsiScopes.Contracts];

    public async Task<SyncSourceResult> RunAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = new EsiRequest($"/characters/{context.CharacterId}/contracts", ContractRoutes.RateGroup, context.CharacterId);
        var pages = await context.Pages.ReadAllAsync(request, cancellationToken, PageVersioning.IndependentPages).ConfigureAwait(false);
        store.SaveObserved(context.CharacterId, clock.GetUtcNow(), MergeById(pages.SelectMany(page => EsiContractJson.ParseContracts(page.Body))));

        return await ReadItemsAsync(context, cancellationToken).ConfigureAwait(false);
    }

    private async Task<SyncSourceResult> ReadItemsAsync(SyncSourceContext context, CancellationToken cancellationToken)
    {
        var pending = store.ItemsToRead(context.CharacterId, ContractRoutes.ItemReadsPerRun + 1);
        var batch = pending.Take(ContractRoutes.ItemReadsPerRun).ToList();

        foreach (var contractId in batch)
        {
            try
            {
                await ReadItemsOfAsync(context, contractId, cancellationToken).ConfigureAwait(false);
            }
            catch (EsiException error) when (error.Kind is EsiErrorKind.RateLimited or EsiErrorKind.Unavailable)
            {
                return SyncSourceResult.PartialCoverage("Contract items paused by ESI limits; the next sync continues.");
            }
        }

        return pending.Count > batch.Count
            ? SyncSourceResult.PartialCoverage("More contract items remain; the next sync continues.")
            : SyncSourceResult.Complete;
    }

    private async Task ReadItemsOfAsync(SyncSourceContext context, long contractId, CancellationToken cancellationToken)
    {
        var path = $"/characters/{context.CharacterId}/contracts/{contractId.ToString(CultureInfo.InvariantCulture)}/items";

        try
        {
            var response = await context.Esi.GetAsync(new EsiRequest(path, ContractRoutes.RateGroup, context.CharacterId), cancellationToken)
                .ConfigureAwait(false);
            store.SaveItems(contractId, clock.GetUtcNow(), EsiContractJson.ParseItems(response.Body));
        }
        catch (EsiException error) when (error.StatusCode == 404)
        {
            store.MarkItemsUnavailable(contractId, clock.GetUtcNow());
        }
    }

    private static List<Contract> MergeById(IEnumerable<Contract> contracts)
    {
        var byId = new Dictionary<long, Contract>();

        foreach (var contract in contracts)
        {
            if (byId.TryGetValue(contract.ContractId, out var seen) && seen != contract)
            {
                throw new SyncImportException("Conflicting contract across pages; retry after the cache expires.");
            }

            byId[contract.ContractId] = contract;
        }

        return [.. byId.Values];
    }
}
